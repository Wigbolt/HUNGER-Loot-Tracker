// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

partial class Loot {
    AtlasDetail atlasDetail;
    void DismissDetail(){
        var old=atlasDetail;
        atlasDetail=null;
        old?.Dispose();
    }
    void NavigateAtlas(int destination){
        if(atlasDetail!=null && page==destination)BackToRuns();
        else SelectPage(destination);
    }
    void BackToRuns(){
        var run=atlasDetail.Run;
        DismissDetail();
        UpdateOverview();
        LayoutHome();
        foreach(RunButton b in reports)if(b.Visible && b.run==run){b.Focus();return;}
        atlasMenu[page].Focus();
    }

    sealed class AtlasDetail:UserControl {
        readonly Loot owner;
        public readonly Expedition Run;
        public readonly int SourcePage;
        readonly string path;
        readonly LootList list;
        readonly RaidScroll bar=new(){AccessibleName="Scroll expedition items"};
        readonly AtlasAction back=new();
        readonly PanelButton share=new(){Text="Copy to share",BackColor=Gold,Cursor=Cursors.Hand};
        readonly PanelButton folder=new(){Text="Open folder",Cursor=Cursors.Hand};
        readonly Dictionary<string,Bitmap> tiles=new();
        readonly int number;
        int wheel;
        string message;
        bool Small=>Width<725;
        int Header=>Height<620?169:196;
        int First=>Header+32;
        int Line=>Height<620?36:39;
        public AtlasDetail(Loot owner,Expedition run,LootList list,string path){
            this.owner=owner;Run=run;this.list=list;this.path=path;
            SourcePage=owner.page;
            number=owner.journal.Count-owner.journal.IndexOf(run);
            AutoScaleMode=AutoScaleMode.None;
            DoubleBuffered=ResizeRedraw=true;
            BackColor=AtlasInk;
            AccessibleName="Expedition details";
            back.Text=back.AccessibleName=SourcePage==1?"Back to session":"Back to expeditions";
            back.draw=(g,r,hot)=>{
                g.Clear(AtlasInk);
                var ink=hot?Color.Wheat:AtlasGold;
                using var arrow=new Font("Segoe MDL2 Assets",15,GraphicsUnit.Pixel);
                TextRenderer.DrawText(g,"\uE72B",arrow,new Rectangle(0,0,22,r.Height),ink,AtlasFlags);
                DashText(g,back.Text,new(25,0,r.Width-25,r.Height),14,ink,true);
            };
            back.Click+=delegate{owner.BackToRuns();};
            owner.dashTips.SetToolTip(share,"Copy the illustrated expedition report to the clipboard");
            share.Click+=delegate{
                try{
                    using var card=owner.ReportImage(path,out _);
                    Clipboard.SetImage(card);
                    message="Report image copied. Paste with Ctrl + V.";
                }catch(Exception e){
                    message=e is System.Runtime.InteropServices.ExternalException?
                        "Clipboard busy. Try again.":"Could not copy the report image.";
                }
                Invalidate();
            };
            folder.Click+=delegate{owner.OpenReports();};
            bar.total=list.Items.Length;
            bar.scroll=ScrollTo;
            Controls.AddRange(new Control[]{back,folder,share,bar});
            Arrange();
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                owner.dashTips.SetToolTip(share,null);
                foreach(var image in tiles.Values)image.Dispose();
                tiles.Clear();
            }
            base.Dispose(disposing);
        }
        protected override void OnResize(EventArgs e){
            base.OnResize(e);
            if(list!=null)Arrange();
        }
        void Arrange(){
            int y=Header==169?9:17;
            back.SetBounds(0,y,166,35);
            share.SetBounds(Width-132,y,132,35);
            folder.SetBounds(Width-262,y,119,35);
            bar.capacity=Math.Max(1,(Height-First-32)/Line);
            bar.Bounds=new Rectangle(Width-15,First,15,bar.capacity*Line);
            bar.Visible=bar.total>bar.capacity;
            ScrollTo(bar.first);
        }
        void ScrollTo(int target){
            int next=Math.Clamp(target,0,Math.Max(0,bar.total-bar.capacity));
            if(next==bar.first)return;
            bar.first=next;
            bar.Invalidate();Invalidate();
        }
        public void Wheel(int delta){
            wheel+=delta;
            ScrollTo(bar.first-wheel/SystemInformation.MouseWheelScrollDelta*2);
            wheel%=SystemInformation.MouseWheelScrollDelta;
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            if(e is HandledMouseEventArgs handled)handled.Handled=true;
            Wheel(e.Delta);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            switch(key){
                case Keys.Escape:case Keys.Alt|Keys.Left:owner.BackToRuns();break;
                case Keys.Up:ScrollTo(bar.first-1);break;
                case Keys.Down:ScrollTo(bar.first+1);break;
                case Keys.PageUp:ScrollTo(bar.first-bar.capacity);break;
                case Keys.PageDown:ScrollTo(bar.first+bar.capacity);break;
                case Keys.Home:ScrollTo(0);break;
                case Keys.End:ScrollTo(bar.total);break;
                default:return base.ProcessCmdKey(ref msg,key);
            }
            return true;
        }
        void Heading(Graphics g,Pen line){
            bool won=Run.result=="Extracted";
            int y=Header==169?48:64;
            int money=Small?182:230;
            int split=Width-money;
            string map=KnownMap(Run.map)?Run.map:"Unknown map";
            int size=Small?25:32;
            using var font=new Font("Palatino Linotype",size,FontStyle.Bold,GraphicsUnit.Pixel);
            var extent=TextRenderer.MeasureText(g,map,font,Size.Empty,TextFormatFlags.NoPadding);
            int badgeX=Math.Min(split-109,extent.Width+16);
            AtlasTitle(g,map,new(0,y,badgeX-6,40),size);
            var badge=new Rectangle(badgeX,y+7,won?93:64,26);
            DashBox(g,badge,won?Color.FromArgb(47,55,49):Color.FromArgb(59,47,44),
                won?Color.FromArgb(66,81,69):Color.FromArgb(103,69,59));
            AtlasText(g,Run.result,badge,13,won?SuccessInk:DeathInk,true);
            string date=RunDate(Run,out var stamp)?stamp.ToString("dd MMM yyyy   HH:mm",CultureInfo.InvariantCulture):"Date unknown";
            string party=Run.party is >=1 and <=3?PartyLabel(Run.party):"Party unknown";
            string duration=Run.TimedSeconds>0?Run.Duration:"Time unknown";
            string cause=Run.cause==null?"":"   ·   "+Run.cause;
            DashText(g,$"{date}   ·   {party}   ·   {duration}{cause}",new(0,y+38,split-5,21),Small?12:14,AtlasSoft);
            string label=won?"Loot value":"Last observed value";
            DashText(g,label+(Run.partial?"  ·  Estimated":""),new(split,y,money,22),Small?12:14,AtlasGold,right:true);
            AtlasMoney(g,Run.value,new(split,y+19,money,41),Small?25:31,true,bold:true);
            int top=Header==169?113:131;
            g.DrawLine(line,0,top,Width,top);
            void Metric(int i,string title,long? value){
                int x=Width*i/4,span=Width/4;
                if(i>0)g.DrawLine(line,x,top+11,x,Header-11);
                int pad=i==0?0:Small?10:20;
                var area=new Rectangle(x+pad,top+(Header==169?4:8),span-pad-5,21);
                DashText(g,title,area,Small?12:13,AtlasSoft);
                area.Offset(0,20);area.Height=26;
                if(value.HasValue)AtlasMoney(g,value.Value,area,Small?16:19,compact:Small);
                else DashText(g,"Unverified",area,Small?13:15,DashMuted);
            }
            Metric(0,"Item value",Run.value-Run.pouch);
            Metric(1,"Loose coins",Run.pouch);
            Metric(2,list.Cached?"Lockbox (est.)":won?"In lockbox":"Saved in lockbox",list.BoxValue);
            Metric(3,list.Cached?"Outside (est.)":"Outside lockbox",Run.value-list.BoxValue);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(AtlasInk);
            using var line=new Pen(AtlasRule);
            if(e.ClipRectangle.Top<First){
                Heading(g,line);
                string id="EXPEDITION  /  "+number.ToString("000");
                if(folder.Left-back.Right>=156)
                    AtlasLabel(g,id,new(back.Right+13,back.Top,folder.Left-back.Right-19,35),11,AtlasSoft,1.3f);
            }
            int right=Width-22,amount=Width*16/100,count=Width*9/100;
            int unit=right-2*amount,box=unit-count,final=box-count,picked=final-count;
            if(bar.total==0){
                string empty=Run.value>Run.pouch?"Item details unavailable for this expedition.":"No item gains recorded.";
                g.DrawLine(line,0,Header,Width,Header);
                AtlasTitle(g,"Loot breakdown",new(0,Header+18,Width,32),22);
                DashText(g,empty,new(0,Header+54,Width,28),15,AtlasSoft);
                if(message!=null)DashText(g,message,new(0,Height-31,Width,28),13,AtlasGold);
                return;
            }
            using var band=new SolidBrush(AtlasRail);
            g.FillRectangle(band,0,Header,Width,32);
            void Title(string text,int x,int w,bool end=false)=>
                DashText(g,text,new(x,Header,w,32),Small?11:13,AtlasGold,true,!end&&x>10,end);
            Title("Item",9,picked-9);Title("Picked",picked,count);Title("At end",final,count);
            Title("Lockbox",box,count);Title("Each",unit,amount-8,true);Title("End value",unit+amount,amount,true);
            using var itemFont=new Font("Segoe UI",Small?12:14,FontStyle.Bold,GraphicsUnit.Pixel);
            int end=Math.Min(bar.total,bar.first+bar.capacity);
            for(int i=bar.first;i<end;i++){
                var item=list.Items[i];
                int y=First+(i-bar.first)*Line;
                if(y+Line<e.ClipRectangle.Top||y>e.ClipRectangle.Bottom)continue;
                g.DrawLine(line,0,y+Line-1,Width-18,y+Line-1);
                var ink=item.Final>0?AtlasPaper:AtlasSoft;
                if(!tiles.TryGetValue(item.Name,out var tile)){
                    tile=tiles[item.Name]=new Bitmap(30,30);
                    using var canvas=Graphics.FromImage(tile);
                    PriceLayer.Tile(canvas,new(0,0,30,30),item.Name);
                }
                g.DrawImageUnscaled(tile,5,y+(Line-30)/2);
                var name=new Rectangle(45,y,picked-50,Line-1);
                const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak;
                int height=TextRenderer.MeasureText(g,item.Name,itemFont,name.Size,flags).Height;
                name.Y+=Math.Max(0,(name.Height-height)/2);
                name.Height=Math.Min(name.Height,height);
                TextRenderer.DrawText(g,item.Name,itemFont,name,ink,flags|TextFormatFlags.EndEllipsis);
                void Qty(int x,int? n,Color color)=>DashText(g,n?.ToString()??"–",new(x,y,count,Line),Small?13:14,color,true,true);
                bool uncertain=Run.partial && item.Final==0;
                Qty(picked,item.Picked,ink);Qty(final,uncertain?null:item.Final,ink);
                if(item.Box>0)DashBox(g,new(box+7,y+(Line-24)/2,count-14,24),Color.FromArgb(65,51,30),Color.FromArgb(132,101,54));
                Qty(box,uncertain?null:item.Box,item.Box>0?AtlasGold:AtlasSoft);
                if(item.Unit.HasValue)AtlasMoney(g,item.Unit.Value,new(unit,y,amount-8,Line),Small?13:15,true,compact:true);
                else DashText(g,"Mixed",new(unit,y,amount-8,Line),12,AtlasSoft,right:true);
                if(item.Final==0)DashText(g,uncertain?"Unverified":"Not held",new(unit+amount,y,amount,Line),12,AtlasSoft,right:true);
                else AtlasMoney(g,item.Value,new(unit+amount,y,amount,Line),Small?13:15,true,compact:true);
            }
            string note=message??(list.Version==0?"Older report. Only verified end counts are available.":
                "Picked counts gains above your starting inventory.");
            DashText(g,note,new(0,Height-31,Width-128,28),12,message==null?AtlasSoft:AtlasGold);
            DashText(g,$"{bar.first+1} – {end} of {bar.total}",new(Width-125,Height-31,123,28),13,AtlasSoft,right:true);
        }
    }
}
