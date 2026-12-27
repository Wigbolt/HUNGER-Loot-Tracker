// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;

partial class Loot {
    sealed partial class TraderPanel {
        public int Symbols {get;private set;} // 0 symbols, 1 selection only, 2 hidden
        enum MarkKind { All,Selected,Listed,Excluded }
        MarkKind markFilter;
        static readonly Rectangle[] markButtons={
            new(0,0,65,56),new(72,0,173,56),new(253,0,158,56),new(419,0,181,56)
        };
        static readonly Color[] markColors={
            Color.FromArgb(231,194,136),Color.FromArgb(146,229,179),
            Color.FromArgb(243,190,108),Color.FromArgb(255,145,123)
        };
        static readonly string[] markLabels={"All","✓ Selected","◆ In list","× Excluded"};

        MarkKind InventoryMark(TraderQuote item,TraderQuote chosen){
            if(!Includes(item.Section)||(!buying&&Array.IndexOf(visibleRows,item)<0))return MarkKind.Excluded;
            return item==chosen?MarkKind.Selected:MarkKind.Listed;
        }
        int[] MarkCounts(){
            int[] counts=new int[4];
            var chosen=sell.FirstOrDefault(sellTab.Matches);
            if(bag!=null)foreach(var item in bag.Inventory)counts[(int)InventoryMark(item,chosen)]++;
            return counts;
        }
        MarkKind EffectiveFilter(int[] counts)=>counts[(int)markFilter]>0?markFilter:MarkKind.All;

        public void FilterClick(int x){
            if(InStash||Symbols!=0||bag==null)return;
            var counts=MarkCounts();
            for(int i=0;i<markButtons.Length;i++){
                if(!markButtons[i].Contains(x,28))continue;
                if(i==0||counts[i]>0)markFilter=EffectiveFilter(counts)==(MarkKind)i?MarkKind.All:(MarkKind)i;
                return;
            }
        }

        public void DrawFilterBar(Graphics g){
            if(InStash||Symbols!=0||bag==null)return;
            var state=g.Save();
            var counts=MarkCounts();
            var active=EffectiveFilter(counts);
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            using var face=new Font("Segoe UI Semibold",24,FontStyle.Regular,GraphicsUnit.Pixel);
            using var small=new Font("Segoe UI Semibold",22,FontStyle.Regular,GraphicsUnit.Pixel);
            using var format=new StringFormat(StringFormat.GenericTypographic){
                LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap
            };
            using var baseFill=new SolidBrush(Color.FromArgb(29,29,28));
            g.FillRectangle(baseFill,0,0,600,56);
            for(int i=0;i<markButtons.Length;i++){
                var r=markButtons[i];
                bool on=active==(MarkKind)i,disabled=i!=0&&counts[i]==0;
                var color=disabled?Color.FromArgb(120,116,106):markColors[i];
                var fill=!on?Color.FromArgb(21,22,19):active switch{
                    MarkKind.Selected=>Color.FromArgb(23,50,39),
                    MarkKind.Excluded=>Color.FromArgb(57,33,28),
                    _=>Color.FromArgb(49,45,36)
                };
                using var background=new SolidBrush(fill);
                using var border=new Pen(on?color:Color.FromArgb(103,96,85),2);
                using var ink=new SolidBrush(color);
                using var muted=new SolidBrush(Color.FromArgb(217,color));
                g.FillRectangle(background,r);
                g.DrawRectangle(border,r.X+1,1,r.Width-2,54);
                if(on)g.FillRectangle(ink,r.X+1,51,r.Width-2,4);
                string count=i==0?"":counts[i].ToString();
                float textWidth=g.MeasureString(markLabels[i],face,600,format).Width;
                float numberWidth=i==0?0:8+g.MeasureString(count,small,600,format).Width;
                float left=r.X+(r.Width-textWidth-numberWidth)/2;
                g.DrawString(markLabels[i],face,ink,new RectangleF(left,0,textWidth+3,56),format);
                if(i!=0)g.DrawString(count,small,muted,new RectangleF(left+textWidth+8,1,numberWidth,56),format);
            }
            g.Restore(state);
        }

        MarkKind StashMark(TraderQuote item){
            // Only compare like-for-like unit prices with a verified local bid.
            if(Restocking||ranks.Length<2||item.Name==null||item.Copper is not >0)return MarkKind.Listed;
            var here=ranks.FirstOrDefault(r=>r.Vendor==view.Shop.Vendor);
            if(here==null||here.Community||here.Bid(item)!=item.Copper)return MarkKind.Listed;
            if(ranks[0].Bid(item) is not int best)return MarkKind.Listed;
            return best>item.Copper?MarkKind.Excluded:MarkKind.Selected;
        }

        public void DrawMarkers(Graphics g){
            if(Symbols==2||bag==null)return;
            var state=g.Save();
            if(!shopCard.IsEmpty)g.ExcludeClip(shopCard);
            var current=Selection;
            var chosen=InStash?null:sell.FirstOrDefault(sellTab.Matches);
            var filter=InStash?MarkKind.All:EffectiveFilter(MarkCounts());
            using var edge=new Pen(Color.FromArgb(255,230,165),4);
            using var pointer=new SolidBrush(Color.FromArgb(255,228,165));
            using var shade=new SolidBrush(Color.FromArgb(37,34,27));
            using var face=new Font("Segoe UI",22,FontStyle.Bold,GraphicsUnit.Pixel);
            using var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=SmoothingMode.None;

            void DrawSlot(TraderQuote item,string sign,MarkKind kind,bool lit=false,bool market=false,Rectangle? bounds=null){
                var r=bounds??IconBox(item);
                if(item==current){
                    if(item.Section=="Stock"){
                        // Desktop capture sees our own marker. Keep the rim samples
                        // and the price row above this item clear on the next scan.
                        foreach(int dx in new[]{-1,1})foreach(int dy in new[]{-1,1}){
                            int x=dx>0?r.Left-2:r.Right+2,y=dy>0?r.Top-2:r.Bottom+2;
                            g.DrawLines(edge,new Point[]{new(x+dx*10,y),new(x,y),new(x,y+dy*10)});
                        }
                        int mid=r.Left+r.Width/2;
                        g.FillPolygon(pointer,new Point[]{new(mid-10,r.Top-19),new(mid+10,r.Top-19),new(mid,r.Top-12)});
                    }else{
                        if(item.Section=="Stash"){
                            // Keep horizontal row samples clear when capture includes our overlay.
                            int left=r.Left-2,right=r.Right+2,top=r.Top-2,bottom=r.Bottom+2;
                            g.DrawLines(edge,new Point[]{new(left+7,top),new(left,top),new(left,bottom),new(left+7,bottom)});
                            g.DrawLines(edge,new Point[]{new(right-7,top),new(right,top),new(right,bottom),new(right-7,bottom)});
                        }else g.DrawRectangle(edge,r.X-2,r.Y-2,r.Width+4,r.Height+4);
                        int x=r.X+r.Width/2,y=r.Y-4;
                        g.FillPolygon(pointer,new Point[]{new(x,y-11),new(x+11,y),new(x,y+11),new(x-11,y)});
                    }
                }
                if(Symbols!=0||sign==null)return;
                var color=markColors[(int)kind];
                if(lit){
                    using var outline=new Pen(color,4);
                    g.DrawRectangle(outline,r.X+2,r.Y+2,r.Width-4,r.Height-4);
                }
                // Keep both symbols outside the central cross sampled by the icon matcher.
                if(market){MarketIcon(g,r.X+3,r.Bottom-29,25,true);return;}
                var tag=new Rectangle(r.X+2,r.Bottom-31,28,28);
                using var ink=new SolidBrush(color);
                var shadow=tag;
                shadow.Offset(1,2);
                g.DrawString(sign,face,shade,shadow,format);
                g.DrawString(sign,face,ink,tag,format);
            }
            var inventoryState=g.Save();
            if(view.InventoryOffset!=0)g.TranslateTransform(view.InventoryOffset/factor,0);
            if(InStash){
                var groups=new System.Collections.Generic.Dictionary<(string,int?),TraderQuote>();
                foreach(var q in buying?sell:visibleRows)
                    if(q.Name!=null)groups[(q.Name,q.Copper)]=q;
                foreach(var slot in view.Stash.Slots??[]){
                    if(!view.Stash.Visible.TryGetValue(slot.Slot,out var bounds)||bounds.IsEmpty)continue;
                    if(!groups.TryGetValue((slot.Name,slot.Copper),out var group))continue;
                    if(Symbols==1&&group!=current)continue;
                    var kind=StashMark(group);
                    DrawSlot(group,kind==MarkKind.Selected?"✓":kind==MarkKind.Excluded?"▼":"◆",kind,bounds:bounds);
                }
            }else foreach(var item in bag.Inventory){
                if(view.ScrollY==null||!VisibleBid(IconBox(item).Y))continue;
                var kind=InventoryMark(item,chosen);
                bool show=filter==MarkKind.All||filter==kind;
                string sign=kind switch{MarkKind.Selected=>"✓",MarkKind.Listed=>"◆",_=>"×"};
                bool market=kind!=MarkKind.Excluded&&!buying&&item.Name!=null&&players.ContainsKey(item.Name);
                DrawSlot(item,show?sign:null,kind,filter==kind,market);
            }
            g.Restore(inventoryState);
            // Only trader stock uses price changes, relative to the prior ask.
            foreach(var item in stock){
                if(Symbols==0&&item.Copper is int price&&price>0&&LastAsk(item) is int prior&&prior>0){
                    if(price*100L<=prior*(100L-threshold))DrawSlot(item,"▲",MarkKind.Selected);
                    else if(price*100L>=prior*(100L+threshold))DrawSlot(item,"▼",MarkKind.Excluded);
                    else DrawSlot(item,"◆",MarkKind.Listed);
                }else if(item==current)DrawSlot(item,null,MarkKind.All);
            }
            g.Restore(state);
        }
    }
}
