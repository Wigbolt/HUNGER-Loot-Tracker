// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    // A pickup missing from a partial final scan is not proof of removal.
    static (int? Final,int? Box,string Status) LootSheetEnd(Expedition run,LootItem row){
        if(run.partial && row.Final==0)return (null,null,"Unverified");
        return (row.Final,row.Box,row.Final==0?"No longer held":null);
    }

    sealed class LootSheet:Control {
        readonly LootList list;
        readonly Expedition run;
        readonly Dictionary<string,Bitmap> icons=new();
        const int TopRow=116,RowHeight=56;
        readonly RaidScroll bar=new();
        int wheel;
        public LootSheet(LootList list,int width,int available){
            this.list=list;
            run=Expedition.Parse(list.Record);
            BackColor=AtlasRail;
            DoubleBuffered=true;
            Width=width;
            // Reserve room for the card even on a 720p display.
            bar.capacity=Math.Clamp((available-TopRow-440)/RowHeight,2,5);
            bar.total=list.Items.Length;
            Height=TopRow+bar.capacity*RowHeight;
            if(bar.total>bar.capacity){
                bar.Bounds=new Rectangle(Width-20,TopRow,16,Height-TopRow);
                bar.AccessibleName="Scroll loot items";
                bar.scroll=ScrollItems;
                Controls.Add(bar);
            }
            AccessibleName="Expedition loot breakdown";
        }
        void ScrollItems(int first){
            first=Math.Clamp(first,0,Math.Max(0,bar.total-bar.capacity));
            if(first==bar.first)return;
            bar.first=first;
            bar.Invalidate();
            Invalidate(new Rectangle(0,TopRow,Width,Height-TopRow));
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            wheel+=e.Delta;
            ScrollItems(bar.first-wheel/SystemInformation.MouseWheelScrollDelta);
            wheel%=SystemInformation.MouseWheelScrollDelta;
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            switch(key){
                case Keys.Up:ScrollItems(bar.first-1);break;
                case Keys.Down:ScrollItems(bar.first+1);break;
                case Keys.PageUp:ScrollItems(bar.first-bar.capacity);break;
                case Keys.PageDown:ScrollItems(bar.first+bar.capacity);break;
                case Keys.Home:ScrollItems(0);break;
                case Keys.End:ScrollItems(bar.total);break;
                default:return base.ProcessCmdKey(ref msg,key);
            }
            return true;
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                if(bar.Parent==null && !bar.IsDisposed)bar.Dispose();
                foreach(var image in icons.Values)image?.Dispose();
            }
            base.Dispose(disposing);
        }
        Bitmap IconFor(string name){
            if(icons.TryGetValue(name,out var image))return image;
            var bytes=PreviewBytes(name);
            if(bytes!=null){
                using var stream=new MemoryStream(bytes,false);
                using var src=new Bitmap(stream);
                image=new Bitmap(src,40,40);
            }
            return icons[name]=image;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            int w=Width,pad=24;
            bool narrow=w<800;
            int span=(w-pad*2)/4;
            void Metric(int i,string title,long? value){
                int x=pad+span*i;
                DashText(g,title,new(x,12,span-5,24),narrow?12:14,AtlasSoft);
                if(value.HasValue)AtlasMoney(g,value.Value,new(x,35,span-8,32),narrow?17:21);
                else DashText(g,"Unverified",new(x,35,span,32),15,AtlasSoft);
            }
            Metric(0,"Item value",run.value-run.pouch);
            Metric(1,"Loose coins",run.pouch);
            Metric(2,list.Cached?"Lockbox (est.)":run.result=="Died"?"Saved in lockbox":"In lockbox",list.BoxValue);
            Metric(3,list.Cached?"Outside (est.)":"Outside lockbox",run.value-list.BoxValue);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,pad,79,w-pad,79);
            int right=w-pad,amount=(int)(w*.15),count=(int)(w*.095);
            int unit=right-2*amount,box=unit-count,final=box-count,picked=final-count;
            using var band=new SolidBrush(AtlasInk);
            g.FillRectangle(band,0,80,w,36);
            void Title(string text,int x,int width,bool end=false){
                DashText(g,text,new(x,80,width,36),narrow?12:14,AtlasGold,true,!end && x!=pad,end);
            }
            Title("Item",pad,picked-pad);
            Title("Picked",picked,count);
            Title("At end",final,count);
            Title("Lockbox",box,count);
            Title("Each",unit,amount-10,true);
            Title("End value",unit+amount,amount,true);
            if(list.Items.Length==0){
                string empty=run.value>run.pouch?"Item details unavailable for this expedition.":"No item gains recorded.";
                DashText(g,empty,new(pad,TopRow,w-2*pad,RowHeight),15,AtlasSoft);
                return;
            }
            for(int i=bar.first;i<Math.Min(bar.total,bar.first+bar.capacity);i++){
                int y=TopRow+(i-bar.first)*RowHeight;
                if(y>e.ClipRectangle.Bottom)break;
                var row=list.Items[i];
                var ink=row.Final>0?AtlasPaper:AtlasSoft;
                g.DrawLine(rule,pad,y+RowHeight-1,right,y+RowHeight-1);
                var tile=new Rectangle(pad,y+7,42,42);
                DashBox(g,tile,Color.FromArgb(17,16,15),row.Box>0?AtlasGold:AtlasRule);
                var icon=IconFor(row.Name);
                if(icon!=null)g.DrawImageUnscaled(icon,pad+1,y+8);
                else AtlasText(g,"?",tile,18,AtlasSoft,true);
                var name=new Rectangle(pad+54,y+4,picked-pad-59,RowHeight-8);
                using var font=new Font("Segoe UI",narrow?12:15,FontStyle.Bold,GraphicsUnit.Pixel);
                TextRenderer.DrawText(g,row.Name,font,name,ink,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
                    TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
                void Qty(int x,int? n,Color color){
                    DashText(g,n?.ToString()??"–",new(x,y,count,RowHeight),16,color,true,true);
                }
                var end=LootSheetEnd(run,row);
                Qty(picked,row.Picked,ink);
                Qty(final,end.Final,ink);
                if(end.Box>0){
                    var pill=new Rectangle(box+4,y+12,count-8,32);
                    DashBox(g,pill,Color.FromArgb(65,51,30),Color.FromArgb(132,101,54));
                    Qty(box,end.Box,AtlasGold);
                }else Qty(box,end.Box,AtlasSoft);
                if(row.Unit.HasValue)AtlasMoney(g,row.Unit.Value,new(unit,y,amount-10,RowHeight),16,true);
                else DashText(g,"Mixed",new(unit,y,amount-10,RowHeight),13,AtlasSoft,right:true);
                if(end.Status!=null)DashText(g,end.Status,new(unit+amount,y,amount,RowHeight),13,AtlasSoft,right:true);
                else AtlasMoney(g,row.Value,new(unit+amount,y,amount,RowHeight),16,true);
            }
        }
    }
}
