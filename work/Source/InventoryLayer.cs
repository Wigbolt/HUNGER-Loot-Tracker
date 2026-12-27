// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot
{
    InventoryLayer inventoryLayer;
    bool inventoryLayerFailed;

    // The recorder and Buddy both see our own labels. Compare only the exposed
    // icon pixels, with the same mask on the sample and each catalog variant.
    // No item or count is copied forward from the previous scan.
    const int ExposedRows=12;
    const int VisibleIconPixels=ExposedRows*20;
    static float CenterAbovePrice(float[] pixels,bool center){
        float sum=0,squares=0;
        int n=0;
        foreach(int i in Batch.Active){
            if(i>=VisibleIconPixels)break;
            sum+=pixels[i];squares+=pixels[i]*pixels[i];n++;
        }
        float norm=MathF.Sqrt(Math.Max(0,squares-sum*sum/n));
        if(norm<.0001f)return 0;
        if(center){
            foreach(int i in Batch.Active)
                pixels[i]=i<VisibleIconPixels?(pixels[i]-sum/n)/norm:0;
        }
        return 1/norm;
    }
    static readonly Lazy<float[]> visibleFactors=new(()=>{
        var result=new float[iconProducts.Length*3];
        for(int i=0;i<result.Length;i++)result[i]=CenterAbovePrice(iconProducts[i/3].variants[i%3],false);
        return result;
    });
    [ThreadStatic] static float[] exposedScores;
    static Product MatchAbovePrice(Bitmap frame,int x,int y){
        var sample=SampleIcon(frame,x,y,false);
        if(CenterAbovePrice(sample,true)==0)return null;
        var scores=Batch.Evaluate(sample);
        var factors=visibleFactors.Value;
        exposedScores??=new float[factors.Length];
        for(int i=0;i<factors.Length;i++)exposedScores[i]=scores[i]*factors[i];
        return Identify(frame,x,y,sample,scores:exposedScores,coreRows:ExposedRows);
    }

    // The label may hide the part that separates two similar silhouettes.
    // Compare horizontal and vertical contrast within the exposed artwork only.
    static double PriceDetail(float[] sample,Product item){
        double best=0;
        foreach(var v in item.variants){
            double aa=0,bb=0,ab=0;
            void Edge(int i,int step){
                double a=sample[i+step]-sample[i],b=v[i+step]-v[i];
                aa+=a*a;bb+=b*b;ab+=a*b;
            }
            for(int y=6;y<ExposedRows;y++)
            for(int x=2;x<=17;x++){
                int i=y*20+x;
                if(x<=15)Edge(i,2);
                if(y+2<ExposedRows)Edge(i,40);
            }
            if(aa*bb>0)best=Math.Max(best,ab/Math.Sqrt(aa*bb));
        }
        return best;
    }

    static bool ConfirmPriceDetail(float[] sample,Product winner,float best,float[] scores){
        double core=KeyCore(sample,winner,ExposedRows);
        if(core<.97)return false;
        double detail=PriceDetail(sample,winner);
        if(detail<.94)return false;
        // Every close competitor must lose both checks. Never resolve a coin
        // or a cosmetic this way, even when it ranks third.
        for(int i=0;i<iconProducts.Length;i++){
            int k=3*i;
            var other=iconProducts[i];
            if(other==winner || best-Math.Max(scores[k],Math.Max(scores[k+1],scores[k+2]))>.035f)continue;
            if(other.skin || other.CoinValue!=0 || core-KeyCore(sample,other,ExposedRows)<.02 ||
               detail-PriceDetail(sample,other)<.05)return false;
        }
        return true;
    }

    UInt128 VisiblePriceSlots(bool full)=>inventoryLayer is {Visible:true} layer && layer.Full==full?layer.PriceSlots:0;

    // A tooltip can hide the header or split a row. Recheck only previously
    // accepted cells for display. Never commit this partial view as inventory.
    static Reading ExposedPrices(Bitmap frame,Reading prior,bool full,Entry hovered,Point pointer,UInt128 labels=default)
    {
        if(prior==null || !prior.valid || prior.full!=full)return null;
        var view=new Reading{valid=true,full=full,capacity=prior.capacity};
        foreach(var e in prior.slots) {
            if(e.slot<1 || e.slot>=100 || e.item==null || e.count<=0)continue;
            var r=e.bounds;
            if(r.Width!=106 || r.Height!=106 || !new Rectangle(Point.Empty,frame.Size).Contains(r))continue;
            int x=r.X,y=r.Y;
            if(!Filled(frame,x,y,106))continue;
            bool fromHover=hovered!=null && r.Contains(pointer) && hovered.bounds==r && hovered.item==e.item &&
                hovered.count==e.count && !EmptyCorners(frame,x,y,106);
            if(!fromHover && (Edge(frame,x,y,106)<18 || CachedMatch(frame,x,y,(full?1200:1000)+e.slot-1,
                priceStrip:(labels & ((UInt128)1<<(e.slot-1)))!=0)!=e.item))continue;
            // A held hover can verify the icon while its stack changes underneath.
            if(!PriceCountMatches(frame,e))continue;
            view.slots.Add(e);
        }
        return view;
    }

    static bool PriceCountMatches(Bitmap frame,Entry e)=>e.item.max==1 ||
        CheckedCount(e.item,RaidAmount(frame,e.item,e.bounds.X+74,e.bounds.Y+77))==e.count;

    void RefreshExposedPrices(Bitmap frame,Reading prior,bool full,Entry hovered=null)
    {
        if(!setup.InventoryPrices || inventoryLayerFailed || !hud.Visible || !hud.locked)return;
        var view=ExposedPrices(frame,prior,full,hovered,GridCursor,VisiblePriceSlots(full));
        if(view!=null)ShowBagPrices(frame,view);
        else HideBagPrices();
    }

    void HideBagPrices()
    {
        if(inventoryLayer?.Visible==true)inventoryLayer.Hide();
    }

    void ShowBagPrices(Bitmap frame,Reading bag)
    {
        if(!setup.InventoryPrices || !hud.Visible || !hud.locked || !overlayEnabled || HubOnly ||
            inventoryLayerFailed || !bag.valid || GetForegroundWindow()!=gameWindow) {
            HideBagPrices();
            return;
        }
        try {
            inventoryLayer??=new InventoryLayer();
            var origin=new Point(PanelOrigin(bag.full?107:1116)+gridOffset.X,gridOffset.Y);
            var pointer=GridCursor;
            inventoryLayer.Present(frame,bag,origin,scale,setup.InventoryPriceSize,pointer,
                Control.MouseButtons!=MouseButtons.None,hover.Visible?hover.Bounds:Rectangle.Empty,
                verified:hoverSample && hoverReason!="unmatched"?hover.Previous(bag.full,pointer):null);
        } catch(Exception ex) {
            HideBagPrices();
            inventoryLayerFailed=true;
            WriteLog("INVENTORY PRICES disabled: "+ex.Message);
        }
    }

    partial class PriceLayer
    {
        InventoryLayer playerLayer;
        bool playerLayerFailed;
        public Action<string> PriceWarning;
        public bool LootLabelsVisible=>playerLayer?.Visible==true;

        void SyncPlayerPrices(bool inline)
        {
            if(!inline || playerLayerFailed) {
                playerLayer?.Hide();
                return;
            }
            try {
                playerLayer??=new InventoryLayer();
                var origin=canvas.IsEmpty?Location:canvas.Location;
                origin.Offset(gridOffset);
                playerLayer.PresentLoot(labels,origin,scale);
            } catch(Exception ex) {
                // Leave the original opaque inline fallback available.
                playerLayer?.Hide();
                playerLayerFailed=true;
                PriceWarning?.Invoke("PLAYER PRICES fallback: "+ex.Message);
            }
        }
    }

    sealed class InventoryLayer : Glass
    {
        // A premultiplied surface keeps the strip translucent and the type opaque.
        CompositionHud renderer;
        int revision;
        public InventoryLayer()
        {
            AutoScaleMode=AutoScaleMode.None;
            DoubleBuffered=false;
            TransparencyKey=Color.Empty;
            SetStyle(ControlStyles.Opaque,true);
        }

        protected override CreateParams CreateParams {
            get { var p=base.CreateParams; p.ExStyle|=0x00200000; return p; } // WS_EX_NOREDIRECTIONBITMAP
        }

        [DllImport("user32.dll",SetLastError=true)]
        static extern bool SetLayeredWindowAttributes(IntPtr window,uint key,byte alpha,uint flags);
        protected override void OnHandleDestroyed(EventArgs e)
        {
            renderer?.Dispose();
            renderer=null;
            base.OnHandleDestroyed(e);
        }


        public bool Full {get;private set;}
        long updated;
        public bool Expired=>Visible && Environment.TickCount64-updated>200;
        public UInt128 PriceSlots {get;private set;}

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if(!SetLayeredWindowAttributes(Handle,0,255,2))
                throw new InvalidOperationException("Windows could not create the price layer.");
        }

        readonly record struct Label(Rectangle Box,long Amount,bool Each,bool Estimate,
            Rectangle Slot=default,Product Item=null,int Count=0,bool Wanted=false);

        public bool Covers(Entry entry)=>Visible && shown.Exists(label=>
            label.Slot==entry.bounds && label.Item==entry.item && label.Count==entry.count);
        List<Label> shown=new(48),next=new(48);
        int sizeIndex,styleIndex;
        float zoom;

        internal static readonly string[] Styles={"Classic","Fade","Engraved","Tinted","Split","Pennant","Tinted Fade"};
        enum Look { Classic,Fade,Engraved,Tinted,Split,Pennant,TintedFade }
        static Size Dimensions(int size)=>new(Math.Min(71,64+size*4),20+size*3);

        static Rectangle PriceBox(int x,int y,Product item,Size dims,float ratio){
            int Px(int v)=>(int)Math.Round(v*ratio);
            int height=Px(dims.Height);
            var box=new Rectangle(Px(x+4),Px(y+102)-height,Px(dims.Width),height);
            // Both the bag and body-loot readers use the cartridge cap from
            // x=74-12 onwards. Reserve three physical pixels for the fade.
            if(item.name=="Heavy Ammunition")
                box.Width=Math.Min(box.Width,Px(x+62)-box.X-3);
            return box;
        }

        // Display precision only. Leave valuation, hover and stack totals in copper.
        internal static long LabelAmount(long amount)=>amount>=10000 ? amount-amount%100 : amount;

        public void Present(Bitmap frame,Reading bag,Point origin,float ratio,int size,Point pointer,
            bool pressing,Rectangle hoverBox,bool preview=false,Entry verified=null)
        {
            updated=Environment.TickCount64;
            int style=Math.Clamp(setup.InventoryPriceStyle,0,Styles.Length-1);
            size=Math.Clamp(size,0,2);
            int Px(int v)=>(int)Math.Round(v*ratio);
            int left=bag.full?107:1116,top=bag.full?224:731,columns=bag.full?12:10;
            int panelX=Px(left),panelY=Px(top);
            var bounds=new Rectangle(origin.X+panelX,origin.Y+panelY,Px(columns*112),
                Px(((bag.capacity+columns-1)/columns)*112));
            next.Clear();
            PriceSlots=0;
            foreach(var slot in bag.slots) {
                var cell=slot.bounds;
                var e=verified!=null && verified.slot==slot.slot && verified.bounds==cell &&
                    (slot.item==null || (slot.item==verified.item && slot.count<1)) ? verified : slot;
                if(e.slot<1 || e.slot>bag.capacity || e.count<1 || e.item==null || e.item.UnitPrice<=0 ||
                    cell.Width!=106 || cell.Height!=106 || !new Rectangle(Point.Empty,frame.Size).Contains(cell) ||
                    cell.X!=left+(e.slot-1)%columns*112 || cell.Y!=top+(e.slot-1)/columns*112 ||
                    (pressing && cell.Contains(pointer)))continue;
                // PointerQuantity may still hold the previous count over an unreadable digit.
                if(e!=slot && !PriceCountMatches(frame,e))continue;
                var (amount,each)=PriceLayer.LabelPrice(e.count,e.item.UnitPrice);
                bool estimate=e.item.name==KeyLabel;
                // Round in the same grid as the captured slot before converting to panel pixels.
                var box=PriceBox(cell.Left,cell.Top,e.item,Dimensions(size),ratio);
                box.Offset(-panelX,-panelY);
                var screen=box;
                screen.Offset(bounds.Location);
                if(!hoverBox.IsEmpty && screen.IntersectsWith(hoverBox))continue;
                PriceSlots|=(UInt128)1<<(e.slot-1);
                next.Add(new(box,LabelAmount(amount),each,estimate,cell,e.item,e.count));
            }
            Commit(bounds,bag.full,ratio,size,style,preview);
        }

        static void LootLabels(List<Label> result,List<TagPrice> tags,int size,float ratio,int top)
        {
            var dims=Dimensions(size);
            foreach(var t in tags) {
                if(t.behindTooltip || t.qty==0 || t.UnitPrice<=0)continue;
                var (amount,each)=PriceLayer.LabelPrice(t.qty,t.UnitPrice);
                var box=PriceBox(t.x,t.y-top,t.product,dims,ratio);
                result.Add(new(box,LabelAmount(amount),each,t.product.name==KeyLabel,Wanted:MarkedMaterial(t.product.name)));
            }
        }

        public void PresentLoot(List<TagPrice> tags,Point origin,float ratio,bool preview=false)
        {
            int Px(int v)=>(int)Math.Round(v*ratio);
            int size=Math.Clamp(setup.InventoryPriceSize,0,2);
            int top=tags[0].panelOffset+70;
            next.Clear();
            LootLabels(next,tags,size,ratio,top);
            Commit(new Rectangle(origin.X,origin.Y+Px(top),Px(1006),Px(1030)),false,ratio,size,
                Math.Clamp(setup.InventoryPriceStyle,0,Styles.Length-1),preview);
        }

        public static void DrawLoot(Graphics g,List<TagPrice> tags)
        {
            int size=Math.Clamp(setup.InventoryPriceSize,0,2);
            var list=new List<Label>(tags.Count);
            LootLabels(list,tags,size,1,0);
            PaintPrices(g,CollectionsMarshal.AsSpan(list),size,1,(Look)Math.Clamp(setup.InventoryPriceStyle,0,Styles.Length-1));
        }

        void Commit(Rectangle bounds,bool full,float ratio,int size,int style,bool preview)
        {
            bool same=styleIndex==style && sizeIndex==size && zoom==ratio && Full==full && Bounds==bounds &&
                CollectionsMarshal.AsSpan(next).SequenceEqual(CollectionsMarshal.AsSpan(shown));
            if(same && Visible)return;
            if(Visible && (bounds!=Bounds || next.Count==0))Hide();
            (shown,next)=(next,shown);
            zoom=ratio;
            sizeIndex=size;
            styleIndex=style;
            Full=full;
            Bounds=bounds;
            if(preview || shown.Count==0)return;
            if(!IsHandleCreated)CreateHandle();
            if(renderer?.Size!=ClientSize) {
                renderer?.Dispose();
                renderer=new CompositionHud(Handle,ClientSize,slide:true);
            }
            renderer.Present(gpu=>gpu.Layer(0,(++revision).ToString(),PaintLabels,1));
            if(!Visible)Show();
        }

        public void PaintLabels(Graphics g)=>PaintPrices(g,CollectionsMarshal.AsSpan(shown),sizeIndex,zoom,(Look)styleIndex);

        public static void Example(Graphics g,int size,int style,Rectangle bounds,long amount=14332,bool slot=false)
        {
            var dims=Dimensions(size);
            var box=new Rectangle(bounds.X+(bounds.Width-dims.Width)/2,bounds.Y+(bounds.Height-dims.Height)/2,dims.Width,dims.Height);
            if(slot)box.Location=new Point(bounds.X+4,bounds.Y+102-dims.Height);
            PaintPrices(g,new[]{new Label(box,LabelAmount(amount),false,false)},size,1f,(Look)style);
        }

        static void PaintPrices(Graphics g,ReadOnlySpan<Label> labels,int sizeIndex,float zoom,Look look)
        {
            var outer=g.Save();
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            int px=Math.Max(8,(int)Math.Round((17+sizeIndex*2)*zoom));
            using var numbers=look==Look.Engraved ? GameFace(px*.9f) :
                new Font("Calibri",px,FontStyle.Bold,GraphicsUnit.Pixel);
            using var fmt=(StringFormat)StringFormat.GenericTypographic.Clone();
            fmt.LineAlignment=StringAlignment.Center;
            using var bg=new SolidBrush(Color.FromArgb(235,15,13,11));
            using var rim=new Pen(Color.FromArgb(183,153,122,75),Math.Max(1,zoom));
            using var text=new SolidBrush(Color.FromArgb(255,249,230));
            using var shade=new SolidBrush(Color.FromArgb(226,4,3,2));
            using var accent=new SolidBrush(Color.Wheat);
            Color Metal(int i)=>i==0?Color.FromArgb(255,211,95):i==1?Color.FromArgb(205,226,245):Color.FromArgb(248,174,113);
            float Measure(string s)=>s.Length==0?0:g.MeasureString(s,numbers,1000,fmt).Width;
            int dot=Math.Max(4,(int)Math.Round((11+sizeIndex)*zoom));
            float pad=.4f*zoom;
            bool split=look==Look.Split;
            int extra=look==Look.Pennant?5:look==Look.Tinted?3:0;
            float minGap=(split?4:1.5f)*zoom;
            float span=(int)Math.Round(Dimensions(sizeIndex).Width*zoom)-(4+extra)*zoom;
            // Fit two pairs of tabular digits once per size, never per ordinary stack.
            float normal=Math.Min(1,(span-2*(dot+pad)-minGap)/(2*Measure("88")));
            foreach(var label in labels) {
                var r=label.Box;
                long value=label.Amount;
                int lead=value>=10000?0:value>=100?1:2;
                int units=(value>=10000?1:0)+(value/100%100>0?1:0)+(value%100>0?1:0);
                if(label.Wanted)WishStar(g,r.Left+8*zoom,r.Top-7*zoom,7*zoom);
                int right=r.Right-1,bottom=r.Bottom-1;
                accent.Color=Metal(lead);
                switch(look) {
                    case Look.Classic:
                        g.FillRectangle(bg,r);
                        g.DrawRectangle(rim,r.X,r.Y,r.Width-1,r.Height-1);
                        break;
                    case Look.TintedFade:
                    case Look.Fade:
                        // Feather all edges so no hard seam crosses the artwork.
                        using(var path=new GraphicsPath()) {
                            path.AddEllipse(r.X-3,r.Y-r.Height/2,r.Width+6,r.Height*2);
                            using var brush=new PathGradientBrush(path) {
                                CenterColor=Color.FromArgb(230,0,0,0),
                                SurroundColors=new[]{Color.FromArgb(0,0,0,0)},
                                FocusScales=new PointF(.67f,.33f)
                            };
                            g.FillRectangle(brush,r.X-3,r.Y-r.Height/2,r.Width+6,r.Height*3/2+2);
                        }
                        break;
                    case Look.Engraved:
                        SlotFrame(g,r);
                        break;
                    case Look.Tinted:
                        g.FillRectangle(shade,r);
                        g.FillRectangle(accent,r.X,r.Y,Math.Max(2,2*zoom),r.Height);
                        break;
                    case Look.Pennant:
                        int cut=Math.Max(2,(int)(5*zoom));
                        Point[] shape={new(r.X,r.Y),new(right,r.Y),new(right-cut,bottom),new(r.X,bottom)};
                        using(var ink=new SolidBrush(Color.FromArgb(244,lead==0?95:lead==1?38:81,
                            lead==0?65:lead==1?55:39,lead==0?16:lead==1?67:26)))g.FillPolygon(ink,shape);
                        g.DrawLine(rim,r.X,bottom,right-cut,bottom);
                        break;
                }
                string prefix=label.Estimate?"~":"",suffix=label.Each?"/ea":"";
                string gold=value>=10000?(value/10000).ToString():"";
                string silver=value/100%100>0?(value/100%100).ToString():"";
                string copper=value%100>0?(value%100).ToString():"";
                float digits=Measure(prefix)+Measure(suffix)+Measure(gold)+Measure(silver)+Measure(copper);
                float space=Math.Min(span,r.Width-(4+extra)*zoom)-units*(dot+pad);
                float gap=units<=1?0:Math.Clamp(space-digits*normal,minGap,(split?5:3)*zoom);
                float fit=Math.Min(normal,(space-gap)/digits);
                float width=digits*fit+units*(dot+pad)+(units-1)*gap;
                float x=r.X+(r.Width-width+(look==Look.Tinted?3:-extra)*zoom)/2;
                float y=r.Y+r.Height/2f;
                void Run(string s,int coin=-1) {
                    if(s.Length==0)return;
                    float w=Measure(s)*fit;
                    if(coin<0 && split)g.FillRectangle(bg,x-zoom,r.Y,w+zoom,r.Height);
                    if(coin>=0) {
                        accent.Color=Metal(coin);
                        if(split) {
                            int l=(int)Math.Round(x-2*zoom);
                            int edge=(int)Math.Round(x+dot+pad+w+2*zoom);
                            g.FillRectangle(bg,l,r.Y,edge-l,r.Height);
                            g.FillRectangle(accent,l,bottom,edge-l,Math.Max(1,zoom));
                            Coin(g,coin,(int)Math.Round(x),(int)Math.Round(y-dot/2f),dot);
                            x+=dot+pad;
                        }
                    }
                    var state=g.Save();
                    g.TranslateTransform(x,y);
                    g.ScaleTransform(fit,1);
                    if(look is Look.Fade or Look.TintedFade or Look.Pennant)g.DrawString(s,numbers,shade,zoom,zoom,fmt);
                    if(look==Look.Engraved)g.DrawString(s,numbers,text,.55f*zoom,0,fmt);
                    g.DrawString(s,numbers,(look is Look.Tinted or Look.TintedFade) && coin>=0?accent:text,0,0,fmt);
                    g.Restore(state);
                    x+=w;
                    if(coin<0)return;
                    if(!split) {
                        Coin(g,coin,(int)Math.Round(x+pad),(int)Math.Round(y-dot/2f),dot);
                        x+=dot+pad;
                    }
                    x+=gap;
                }
                Run(prefix);
                Run(gold,0);
                Run(silver,1);
                Run(copper,2);
                Run(suffix);
            }
            g.Restore(outer);
        }
    }
}
