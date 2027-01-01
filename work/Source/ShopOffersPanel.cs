// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    const int ShopOffersPage=6;
    ShopOffersPanel atlasShopOffers;

    void LayoutShopOffers(Rectangle bounds){
        if(page!=ShopOffersPage){atlasShopOffers?.Hide();return;}
        if(atlasShopOffers==null){
            atlasShopOffers=new ShopOffersPanel(Pilot,SetRailClock){Visible=false};
            Controls.Add(atlasShopOffers);
        }
        atlasShopOffers.Bounds=bounds;
        atlasShopOffers.Show();
        atlasShopOffers.BringToFront();
        atlasShopOffers.ReadOffers();
    }

    sealed partial class ShopOffersPanel:UserControl {
        static readonly Color Ink=Color.FromArgb(0x25,0x24,0x22),Paper=Color.FromArgb(0xf8,0xf3,0xe9),
            Soft=Color.FromArgb(0xc8,0xbc,0xa9),Accent=Color.FromArgb(0xf6,0xbf,0x66),
            PanelInk=Color.FromArgb(0x21,0x1f,0x1c),Rule=Color.FromArgb(0x4b,0x42,0x36),
            RowRule=Color.FromArgb(0x39,0x35,0x2f),ActiveInk=Color.FromArgb(0x39,0x2f,0x22);
        static readonly CultureInfo ClockCulture=CultureInfo.InvariantCulture;
        const string StockNote="Stock quantities unknown · More items may be available";
        const string SearchHint="Search items across traders";
        const TextFormatFlags Wrap=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|
            TextFormatFlags.EndEllipsis;
        readonly TraderPilot pilot;
        readonly Dictionary<string,string> names;
        readonly Timer timer=new(){Interval=1000};
        readonly ToolTip offerTip=new UiToolTip();
        readonly TextBox query=new(){BorderStyle=BorderStyle.None,ForeColor=Paper,BackColor=PanelInk,
            AccessibleName=SearchHint};
        readonly Label queryHint=new(){Text=SearchHint,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,
            ForeColor=Soft,BackColor=PanelInk,Cursor=Cursors.IBeam,AccessibleRole=AccessibleRole.None};
        readonly ShopList traders=new("Traders"),offers=new("Confirmed buy offers");
        readonly RaidScroll traderScroll=CreateScrollBar("Scroll traders"),offerScroll=CreateScrollBar("Scroll shop offers");
        readonly Label status=new(){AutoEllipsis=true,TextAlign=ContentAlignment.MiddleRight,ForeColor=Soft};
        readonly Label emptyTitle=new(){TextAlign=ContentAlignment.MiddleCenter,ForeColor=Paper,BackColor=PanelInk};
        readonly Label emptyDetail=new(){TextAlign=ContentAlignment.MiddleCenter,ForeColor=Soft,BackColor=PanelInk};
        readonly RadioButton[] ranks=new RadioButton[4];
        readonly Dictionary<(int,UiFont.Weight),Font> fonts=new();
        readonly Dictionary<(string,int),Bitmap> tiles=new();
        Rectangle title,search,reputation,legend,panel,header,headings,foot,ranksLabel;
        string term="",beforeSearch,topBeforeSearch;
        ShopTrader[] catalog=[],shown=[];
        ShopTrader selected;
        PilotResult[] prices;
        CommunityReadState readState;
        int rank=1;
        public int Rank=>rank;
        long now;
        float uiScale;
        bool compact,binding,pickedTrader;

        readonly Action<string> showReset;
        public ShopOffersPanel(TraderPilot pilot,Action<string> showReset){
            this.showReset=showReset;
            this.pilot=pilot;
            names=CommunityItemNames();
            BackColor=Ink;
            DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;
            AccessibleName="Shop offers";
            query.TabIndex=0;
            traders.TabIndex=5;
            offers.TabIndex=6;
            Controls.AddRange([query,traders,offers,traderScroll,offerScroll,status,emptyTitle,emptyDetail]);
            Controls.Add(queryHint);
            queryHint.BringToFront();
            traderScroll.scroll=next=>traders.ScrollTo(next);
            offerScroll.scroll=next=>offers.ScrollTo(next);
            traders.Scrolled=()=>{if(!binding)BindScrollBar(traders,traderScroll);};
            offers.Scrolled=()=>{
                BindScrollBar(offers,offerScroll);
                if(offers.Visible)SetOfferTip(OfferHintAt(offers.PointToClient(Cursor.Position)));
            };
            offers.MouseMove+=(_,e)=>SetOfferTip(OfferHintAt(e.Location));
            offers.MouseLeave+=(_,_)=>SetOfferTip(null);
            for(int i=0;i<ranks.Length;i++){
                int level=i+1;
                var button=new RankChoice(this,level){TabIndex=level,Checked=level==rank,TabStop=level==rank};
                button.Click+=(_,_)=>SelectRank(level);
                ranks[i]=button;
                Controls.Add(button);
            }
            queryHint.Click+=(_,_)=>query.Focus();
            query.TextChanged+=(_,_)=>{UpdateSearchHint();Search();};
            query.GotFocus+=(_,_)=>UpdateSearchHint();
            query.LostFocus+=(_,_)=>UpdateSearchHint();
            traders.DrawItem+=DrawTrader;
            traders.SelectedIndexChanged+=(_,_)=>{
                if(binding)return;
                pickedTrader=true;
                SelectTrader(shown.ElementAtOrDefault(traders.SelectedIndex));
            };
            offers.DrawItem+=DrawOffer;
            timer.Tick+=(_,_)=>{if(FindForm()?.WindowState!=FormWindowState.Minimized)ReadOffers();};
        }

        public void ReadOffers(){
            _=pilot.Refresh();
            UpdateOffers(pilot.Prices,pilot.ReadState,pilot.Now.ToUnixTimeSeconds());
        }

        void UpdateOffers(PilotResult[] snapshot,CommunityReadState state,long seconds){
            bool changed=!ReferenceEquals(prices,snapshot);
            bool expiry=catalog.Any(trader=>trader.Until<=seconds+5);
            long previous=now;
            now=seconds;
            bool statusChanged=readState!=state;
            readState=state;
            if(changed || expiry){
                prices=snapshot;
                bool first=!pickedTrader && term.Length==0 && catalog.All(trader=>!trader.Until.HasValue);
                catalog=ShopTraders(prices,names,rank,now);
                BindTraders(restore:first?catalog.FirstOrDefault()?.Vendor:null,reveal:first);
            }
            if(statusChanged || changed || expiry){
                UpdateFeedback();
                Invalidate();
            }
            if(previous!=seconds && !changed && !expiry)UpdateCountdowns(previous);
            UpdateRailReset();
        }

        void UpdateRailReset(){
            showReset(readState==CommunityReadState.Current?NextShopReset(prices??[],rank,now):"");
        }

        void UpdateCountdowns(long previous){
            if(selected?.Until.HasValue==true)InvalidateDigits(this,ResetDigits());
            if(shown.Length==0 || !traders.Visible || !traders.IsHandleCreated)return;
            // Clock ticks must not send the native list through its focused-row paint cycle.
            // Normal draws always reconstruct the current text from the same clock state.
            using var surface=traders.CreateGraphics();
            int selectedIndex=traders.SelectedIndex;
            for(int i=traders.TopIndex;i<shown.Length;i++){
                var bounds=traders.GetItemRectangle(i);
                if(bounds.Top>=traders.ClientSize.Height)break;
                var trader=shown[i];
                if(trader.Until is not long until || ShortClock(until-previous)==ShortClock(until-now))continue;
                var digits=TraderTextBounds(trader,bounds).Digits;
                var visible=Rectangle.Intersect(traders.ClientRectangle,digits);
                if(visible.Width>0 && visible.Height>0)DrawTraderClockPatch(surface,trader,digits,visible,i==selectedIndex);
            }
        }

        static void InvalidateDigits(Control control,Rectangle digits){
            if(!control.IsHandleCreated || digits.Width<=0 || digits.Height<=0)return;
            // Timer frames replace the text in place without a separate background erase.
            var rect=new NativeRect{left=digits.Left,top=digits.Top,right=digits.Right,bottom=digits.Bottom};
            InvalidateRect(control.Handle,in rect,false);
        }

        [DllImport("user32.dll")]
        static extern bool InvalidateRect(IntPtr window,in NativeRect bounds,bool erase);

        protected override void OnVisibleChanged(EventArgs e){
            base.OnVisibleChanged(e);
            if(Visible)timer.Start();
            else timer.Stop();
        }

        protected override void OnSizeChanged(EventArgs e){
            base.OnSizeChanged(e);
            LayoutContent(DeviceDpi);
        }

        protected override void OnDpiChangedAfterParent(EventArgs e){
            base.OnDpiChangedAfterParent(e);
            LayoutContent(DeviceDpi);
        }

        protected override bool ProcessCmdKey(ref Message message,Keys key){
            if(key==(Keys.Control|Keys.F)){query.Focus();query.SelectAll();return true;}
            if(key==Keys.Escape && query.TextLength>0){query.Clear();return true;}
            return base.ProcessCmdKey(ref message,key);
        }

        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left && search.Contains(e.Location))query.Focus();
        }

        protected override void Dispose(bool disposing){
            if(disposing){
                timer.Dispose();
                offerTip.Dispose();
                foreach(var tile in tiles.Values)tile.Dispose();
            }
            base.Dispose(disposing);
            if(disposing)foreach(var font in fonts.Values)font.Dispose();
        }

        void Search(){
            var next=query.Text.Trim();
            if(term==next)return;
            if(term.Length==0){
                beforeSearch=selected?.Vendor;
                topBeforeSearch=TopVendor();
            }
            term=next;
            BindTraders(restore:term.Length==0?beforeSearch:null,
                first:term.Length==0?topBeforeSearch:null,reveal:term.Length>0,resetOffers:true);
        }

        void UpdateSearchHint(){
            queryHint.Visible=query.TextLength==0 && !query.Focused;
            Invalidate(search);
        }

        void SelectRank(int value){
            if(rank==value)return;
            rank=value;
            for(int i=0;i<ranks.Length;i++){
                var choice=ranks[i];
                choice.Checked=i==rank-1;
                choice.TabStop=choice.Checked;
            }
            catalog=ShopTraders(prices??[],names,rank,now);
            BindTraders(resetOffers:true,rankChanged:true);
            UpdateRailReset();
        }

        string TopVendor()=>traders.Items.Count==0?null:(string)traders.Items[traders.TopIndex];

        void BindTraders(string restore=null,string first=null,bool reveal=false,bool resetOffers=false,bool rankChanged=false){
            var old=selected;
            var top=first??TopVendor();
            int traderTop=traders.TopIndex,offerTop=offers.TopIndex;
            shown=SearchShopTraders(catalog,term);
            int next=Array.FindIndex(shown,trader=>trader.Vendor==(restore??old?.Vendor));
            if(next<0 && shown.Length>0)next=0;
            binding=true;
            traders.BeginUpdate();
            try{
                if(!traders.Items.Cast<string>().SequenceEqual(shown.Select(trader=>trader.Vendor))){
                    traders.Items.Clear();
                    traders.Items.AddRange(shown.Select(trader=>trader.Vendor).ToArray());
                }
                if(traders.SelectedIndex!=next)traders.SelectedIndex=next;
                if(shown.Length>0 && (!reveal || first!=null)){
                    int offset=rankChanged?traderTop:Array.FindIndex(shown,trader=>trader.Vendor==top);
                    if(offset>=0)traders.ScrollTo(offset);
                }
                if(reveal && next>=0 && (next<traders.TopIndex ||
                    next>=traders.TopIndex+Math.Max(1,traders.ClientSize.Height/traders.ItemHeight)))
                    traders.ScrollTo(next);
            }finally{
                traders.EndUpdate();
                binding=false;
            }
            BindScrollBar(traders,traderScroll);
            var nextTrader=shown.ElementAtOrDefault(next);
            SelectTrader(nextTrader,resetOffers,rankChanged && old?.Vendor==nextTrader?.Vendor?offerTop:null);
        }

        void SelectTrader(ShopTrader trader,bool reset=false,int? rankTop=null){
            var prior=selected;
            selected=trader;
            var rows=trader?.Offers??[];
            bool newRestock=prior?.Until!=trader?.Until &&
                (prior?.Until is not long before || trader?.Until is not long after || Math.Abs(before-after)>5);
            reset|=prior?.Vendor!=trader?.Vendor || newRestock;
            if(!offers.Items.Cast<ShopOffer>().SequenceEqual(rows)){
                SetOfferTip(null);
                int top=rankTop??(reset || offers.Items.Count==0?0:offers.TopIndex);
                var focused=offers.SelectedItem as ShopOffer;
                offers.BeginUpdate();
                try{
                    offers.Items.Clear();
                    offers.Items.AddRange(rows);
                    if(!reset && focused!=null){
                        int index=Array.FindIndex(rows,row=>row.Name==focused.Name && row.Badge==focused.Badge);
                        offers.SelectedIndex=index;
                        if(offers.Focused && index>=0)
                            top=Math.Clamp(top,index-offers.PageSize+1,index);
                    }
                    offers.ScrollTo(top);
                }finally{offers.EndUpdate();}
            }else if(reset && rows.Length>0){
                offers.ClearSelected();
                if(!rankTop.HasValue)offers.ScrollTo(0);
            }
            offers.AccessibleDescription=(trader?.Vendor??"All traders")+
                $", Reputation {rank}, {rows.Length} confirmed buy offers. "+StockNote;
            if(prior?.Vendor!=trader?.Vendor){
                int oldIndex=Array.FindIndex(shown,x=>x.Vendor==prior?.Vendor);
                if(oldIndex>=0)traders.Invalidate(traders.GetItemRectangle(oldIndex));
                if(traders.SelectedIndex>=0)traders.Invalidate(traders.GetItemRectangle(traders.SelectedIndex));
            }
            var oldPanel=panel;
            LayoutOfferPanel(rankTop);
            UpdateFeedback();
            // A shorter list exposes part of the old surface, including its footer.
            Invalidate(Rectangle.Union(oldPanel,panel));
        }

        bool HasRankOffers=>catalog.Any(trader=>trader.Offers.Length>0);

        void UpdateFeedback(){
            string saved=HasRankOffers?"saved data":catalog.Any(trader=>trader.Until.HasValue)?"saved resets":null;
            status.Text=readState switch{
                CommunityReadState.Ready or CommunityReadState.Loading when saved!=null=>$"Syncing · Showing {saved}",
                CommunityReadState.Saved when saved!=null=>$"Showing {saved}",
                CommunityReadState.Offline when saved!=null=>$"Could not sync · Showing {saved}",
                _=>""
            };
            (emptyTitle.Text,emptyDetail.Text)=EmptyMessage();
        }

        int Px(float n)=>(int)Math.Round(n*uiScale);
        Font Face(int size,UiFont.Weight weight=UiFont.Weight.Regular){
            size=Math.Max(1,Px(size));
            if(!fonts.TryGetValue((size,weight),out var face))
                fonts[(size,weight)]=face=UiFont.Pixels(size,weight);
            return face;
        }

        static int Measure(string text,Font face)=>TextRenderer.MeasureText(text,face,Size.Empty,
            TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width;

        void TextAt(Graphics g,string value,Rectangle bounds,int size,Color color,UiFont.Weight weight=UiFont.Weight.Regular,
            TextFormatFlags align=0,bool wrap=false){
            if(bounds.Width<=0 || bounds.Height<=0)return;
            var face=Face(size,weight);
            if(wrap){
                int textH=TextRenderer.MeasureText(g,value,face,bounds.Size,Wrap).Height;
                int dy=Math.Max(0,(bounds.Height-textH)/2);
                bounds.Y+=dy;
                bounds.Height-=dy;
            }
            TextRenderer.DrawText(g,value,face,bounds,color,(wrap?Wrap:AtlasFlags)|align|TextFormatFlags.PreserveGraphicsClipping);
        }

        void LayoutContent(int dpi){
            if(Width<400 || Height<220)return;
            // Keep the two columns usable at the launcher's fixed physical-pixel minimum size.
            float scale=Math.Min(dpi/96f,Width/646f);
            if(uiScale!=scale){
                uiScale=scale;
                queryHint.Font=query.Font=Face(15);
                status.Font=Face(13);
                emptyTitle.Font=Face(18,UiFont.Weight.Bold);
                emptyDetail.Font=Face(13);
                traders.Font=Face(14,UiFont.Weight.Semibold);
                offers.Font=Face(16);
            }
            compact=(Width+Left)/uiScale<=1100;
            int margin=Px(compact?16:32),top=Px(compact?18:28),gap=Px(compact?12:20),inner=Width-2*margin;
            int rail=compact?Px(220):Math.Clamp((int)(inner*.29f),Px(258),Px(330));
            int right=Width-margin,bodyLeft=margin+rail+gap;
            int choice=Px(compact?31:34),groupInset=Px(4),fieldH=Px(40);
            int groupLabel=Measure("Reputation",Face(13,UiFont.Weight.Semibold))+Px(24);
            int groupW=groupLabel+4*choice+2*groupInset;
            title=new Rectangle(margin,top,Measure("Shop offers",Face(25,UiFont.Weight.Bold))+Px(3),fieldH);
            reputation=new Rectangle(right-groupW,top+Px(1),groupW,fieldH-Px(2));
            ranksLabel=new Rectangle(reputation.Left+Px(12),reputation.Top,groupLabel-Px(16),reputation.Height);
            for(int i=0;i<ranks.Length;i++)
                ranks[i].SetBounds(reputation.Left+groupLabel+i*choice,reputation.Top+groupInset,choice-Px(1),reputation.Height-2*groupInset);
            int fieldLeft=title.Right+Px(compact?10:16),fieldRight=reputation.Left-Px(compact?10:16);
            int fieldW=compact?fieldRight-fieldLeft:Math.Min(fieldRight-fieldLeft,(int)(inner*.36f));
            int fieldX=compact?fieldLeft:Math.Clamp((Width-fieldW)/2,fieldLeft,fieldRight-fieldW);
            search=new Rectangle(fieldX,top,fieldW,fieldH);
            query.SetBounds(search.X+Px(42),search.Y+(search.Height-query.PreferredHeight)/2,
                Math.Max(1,search.Width-Px(54)),query.PreferredHeight);
            queryHint.SetBounds(query.Left,search.Top+Px(2),query.Width,search.Height-Px(4));
            queryHint.Text=Measure(SearchHint,queryHint.Font)<=queryHint.Width?SearchHint:"Search items";
            int legendTop=search.Bottom+Px(compact?11:17);
            int legendHeight=Math.Max(Face(19,UiFont.Weight.Bold).Height,Face(13).Height)+Px(16);
            legend=new Rectangle(margin,legendTop,rail,legendHeight);
            status.SetBounds(bodyLeft,legendTop,right-bodyLeft,legendHeight-Px(8));
            int body=legend.Bottom;
            int oldTop=traders.Items.Count==0?0:traders.TopIndex;
            traders.ItemHeight=Px(64);
            int scrollW=Px(13);
            traders.SetBounds(margin,body,rail-scrollW,Height-body-Px(compact?16:44));
            traderScroll.SetBounds(traders.Right,body,scrollW,traders.Height);
            traders.ScrollTo(oldTop);
            BindScrollBar(traders,traderScroll);
            panel=new Rectangle(bodyLeft,body,right-bodyLeft,0);
            LayoutOfferPanel();
            Invalidate();
        }

        void LayoutOfferPanel(int? restoreTop=null){
            if(uiScale<=0 || panel.Width<=0)return;
            int maxHeight=traders.Height;
            int inset=Px(compact?12:24);
            int timerW=Px(25)+Measure(ResetCaption(selected),Face(14))+Px(14)+
                Measure(selected?.Until.HasValue==true?"0d 00:00:00":"—",Face(22,UiFont.Weight.Semibold));
            int nameW=Measure(selected?.Vendor??"Traders",Face(compact?20:23,UiFont.Weight.Bold));
            bool stack=nameW+Px(16)+timerW>panel.Width-2*inset;
            header=new Rectangle(panel.X,panel.Y,panel.Width,Px(stack?82:62));
            headings=new Rectangle(panel.X,header.Bottom,panel.Width,Px(34));
            int rowH=Px(51);
            int noteLine=Measure(StockNote,Face(13))+Measure("20 confirmed offers",Face(13,UiFont.Weight.Semibold))+Px(14);
            int footerH=Px(noteLine>panel.Width-2*inset?59:45);
            int need=selected is {Offers.Length:>0}?rowH*selected.Offers.Length:Px(176);
            int listH=Math.Min(need,Math.Max(rowH,maxHeight-header.Height-headings.Height-footerH));
            foot=new Rectangle(panel.X,headings.Bottom+listH,panel.Width,footerH);
            panel.Height=foot.Bottom-panel.Top;
            int top=restoreTop??offers.TopIndex;
            offers.ItemHeight=rowH;
            int scrollW=offers.Items.Count*rowH>listH?Px(13):0;
            offers.SetBounds(panel.X+1,headings.Bottom,panel.Width-2-scrollW,listH);
            offerScroll.SetBounds(offers.Right,offers.Top,scrollW,listH);
            offers.Visible=offers.Items.Count>0;
            emptyTitle.Visible=emptyDetail.Visible=offers.Items.Count==0;
            int y=headings.Bottom+listH/2;
            emptyTitle.SetBounds(panel.Left+inset,y-Px(31),panel.Width-2*inset,Px(29));
            emptyDetail.SetBounds(panel.Left+inset,y,panel.Width-2*inset,Px(44));
            offers.ScrollTo(top);
            BindScrollBar(offers,offerScroll);
        }

        public static void BindScrollBar(ShopList list,RaidScroll bar){
            int total=list.Items.Count,capacity=list.PageSize;
            int first=Math.Clamp(list.TopIndex,0,Math.Max(0,total-capacity));
            bool visible=total>capacity && bar.Width>0;
            if(bar.first==first && bar.total==total && bar.capacity==capacity && bar.Visible==visible)return;
            bar.total=total;
            bar.capacity=capacity;
            bar.first=first;
            bar.Visible=visible;
            bar.Invalidate();
        }

        public static RaidScroll CreateScrollBar(string name)=>new(){
            AccessibleName=name,BackColor=Ink,TrackColor=PanelInk,ThumbColor=Color.FromArgb(0x78,0x68,0x4f),TrackWidth=5
        };

        public static string ShortClock(long seconds)=>seconds switch{
            <60=>seconds.ToString(ClockCulture)+"s",
            <3600=>FormattableString.Invariant($"{seconds/60}:{seconds%60:00}"),
            <86400=>FormattableString.Invariant($"{seconds/3600}h {seconds/60%60:00}m"),
            _=>FormattableString.Invariant($"{seconds/86400}d {seconds/3600%24}h")
        };
        static string LongClock(long seconds){
            string clock=FormattableString.Invariant($"{seconds/3600%24:00}:{seconds/60%60:00}:{seconds%60:00}");
            return seconds<86400?clock:FormattableString.Invariant($"{seconds/86400}d {clock}");
        }
        static string ResetCaption(ShopTrader trader)=>trader?.Until==null?"Next reset unknown":
            trader.Offers.Length==0?"Reported reset in":"Shop resets in";
        long? Remaining(ShopTrader trader)=>trader?.Until-now;

        sealed class RankChoice:RadioButton {
            readonly ShopOffersPanel shop;
            readonly int level;
            public RankChoice(ShopOffersPanel shop,int level){
                this.shop=shop;
                this.level=level;
                AutoCheck=false;
                Cursor=Cursors.Hand;
                Text=level.ToString(ClockCulture);
                AccessibleName="Reputation "+Text;
                Appearance=Appearance.Button;
                FlatStyle=FlatStyle.Flat;
                DoubleBuffered=true;
            }
            protected override bool ProcessCmdKey(ref Message msg,Keys key){
                int next=key switch{Keys.Left=>Math.Max(1,level-1),Keys.Right=>Math.Min(4,level+1),_=>0};
                if(next==0)return base.ProcessCmdKey(ref msg,key);
                shop.SelectRank(next);
                shop.ranks[next-1].Focus();
                return true;
            }
            protected override void OnPaint(PaintEventArgs e){
                var bounds=ClientRectangle;
                var g=e.Graphics;
                g.Clear(PanelInk);
                bool hot=bounds.Contains(PointToClient(Cursor.Position));
                if(Checked || hot)shop.Round(g,bounds,5,Checked?Color.FromArgb(0x46,0x38,0x24):ActiveInk,
                    Checked?Color.FromArgb(0xd4,0xa5,0x57):Rule);
                shop.TextAt(g,Text,bounds,14,Checked?Accent:Soft,UiFont.Weight.Semibold,TextFormatFlags.HorizontalCenter);
                if(Focused && ShowFocusCues)shop.FocusRing(g,bounds);
            }
        }

        public sealed class ShopList:ListBox {
            public Action Scrolled;
            int wheel;
            public int PageSize=>Math.Max(1,ClientSize.Height/ItemHeight);

            public ShopList(string name){
                AccessibleName=name;
                IntegralHeight=false;
                DrawMode=DrawMode.OwnerDrawFixed;
                BackColor=Ink;
                ForeColor=Paper;
                BorderStyle=BorderStyle.None;
            }

            protected override CreateParams CreateParams{
                get{
                    var parameters=base.CreateParams;
                    parameters.Style&=~0x00200000; // WS_VSCROLL, replaced by the launcher scrollbar.
                    return parameters;
                }
            }

            public void ScrollTo(int target){
                int next=Math.Clamp(target,0,Math.Max(0,Items.Count-PageSize));
                if(Items.Count>0 && TopIndex!=next)TopIndex=next;
            }

            protected override void OnMouseWheel(MouseEventArgs e){
                if(e is HandledMouseEventArgs handled)handled.Handled=true;
                wheel+=e.Delta;
                int steps=wheel/SystemInformation.MouseWheelScrollDelta;
                wheel%=SystemInformation.MouseWheelScrollDelta;
                int lines=SystemInformation.MouseWheelScrollLines;
                if(steps!=0)ScrollTo(TopIndex-steps*(lines<0?PageSize:lines));
            }

            protected override void WndProc(ref Message message){
                const int KeyDown=0x100,SetTopIndex=0x197,SetCurrentSelection=0x186;
                base.WndProc(ref message);
                if(message.Msg is KeyDown or SetTopIndex or SetCurrentSelection)Scrolled?.Invoke();
            }
        }
    }
}
