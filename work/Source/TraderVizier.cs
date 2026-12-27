// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Loot {
    sealed partial class TraderPanel {
        public void RefreshMarkers(){markers?.Invalidate();filters?.Invalidate();}
        bool SelectionOffscreen=>view.ScrollY is int scroll && !VisibleBid(BidSlot(ActiveTab.Choice,scroll).Y);
        string PendingSellText=>!buying && ActiveTab.Pending && bag!=null ?
            (SelectionOffscreen?"Selected item out of view":"Checking selected item…"):null;
        string ItemStatus()=>InStash&&!buying?(sellTab.Pending?"Selected stash item unavailable. Choose another item.":
            sell.Length>0?"No matching items":view.Stash.Status):
            buying&&buyTab.Pending?"Selected offer unavailable. Wait or choose another item.":
            PendingSellText==null?EmptyListStatus(buying,bag,view.ScrollY,buying?stock.Length:sell.Length):
            SelectionOffscreen?"Scroll back to the selected item or choose another row.":
            "Waiting for a second scan to confirm this item.";
        static string EmptyListStatus(bool buying,TraderSnapshot bag,int? scrollY,int count){
            // Stock can be ready before the Items header is visible.
            if(buying)return count>0?"No matching items":"Reading shop prices…";
            if(bag?.InventorySeen!=true)return scrollY==null?"Items header not detected":"Checking item prices…";
            return count==0?"No sell items detected":"No matching items";
        }
        static string BadgeLabel(TraderQuote q){
            if(q.Badge is not int n)return "—";
            if(q.Section is "Stock" or "Stash")return n.ToString();
            if(q.Name is "Bag of Maratha" or "Grenadier's Battlepack" or "Leather Barrel Bag" or
                "Muriel's Box" or "Old Satchel" or "Ragged Sack" or "Zealot's Tower" or "Grubber's Purse")return "▦ "+n;
            if(q.Name==null||q.Name.EndsWith("Ammunition")||q.Name=="Fresh Gunpowder")return n.ToString();
            var item=products.FirstOrDefault(p=>p.name==q.Name);
            return n==1||item?.max>=n?"×"+n:n.ToString();
        }
        static Color Hue(int rgb)=>Color.FromArgb(255,Color.FromArgb(rgb));
        static readonly Color playerBlue=Hue(0x9ec9da);
        static void MarketIcon(Graphics g,int x,int y,int size,bool shadow=false){
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(size/20f,size/20f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var shop=new GraphicsPath();
            shop.AddLines(new Point[]{new(2,8),new(4,3),new(16,3),new(18,8)});
            for(int i=14;i>=2;i-=4)shop.AddArc(i,6,4,4,0,180);
            shop.CloseFigure();
            shop.AddLines(new Point[]{new(4,10),new(4,17),new(16,17),new(16,10)});
            shop.StartFigure();
            shop.AddLines(new Point[]{new(7,17),new(7,13),new(10,13),new(10,17)});
            if(shadow){
                using var outline=new Pen(Hue(0x25231b),3.2f){LineJoin=LineJoin.Round};
                g.DrawPath(outline,shop);
            }
            using var pen=new Pen(playerBlue,1.65f){LineJoin=LineJoin.Round};
            g.DrawPath(pen,shop);
            g.Restore(state);
        }
        static readonly Color paper=Hue(0x242422),field=Hue(0x1b1b19),edge=Hue(0x554b3c),
            ink=Hue(0xf4eee1),dim=Hue(0xc3b8a7),accent=Hue(0xe5c180),active=Hue(0x3e372b),
            green=Hue(0xa5d6b3),amber=Hue(0xf0b461),red=Hue(0xedab99);
        public void PaintVizier(Graphics g){
            var original=g.Save();
            if(!shopCard.IsEmpty){
                var hole=shopCard;
                hole.Offset(-LeftX,-TopY);
                g.ExcludeClip(hole);
            }
            g.ScaleTransform(Unit,Unit);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var format=new StringFormat(StringFormat.GenericTypographic){
                LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
            using var mono=new Font("Consolas",11,FontStyle.Regular,GraphicsUnit.Pixel);
            Font Face(int size,bool bold=false){
                if(!dashboardFonts.TryGetValue((size,bold),out var f))
                    dashboardFonts[(size,bold)]=f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                return f;
            }
            void TextAt(string text,int x,int y,int w,int h,Color color,int size=14,bool bold=false,bool right=false){
                format.Alignment=right?StringAlignment.Far:StringAlignment.Near;
                using var brush=new SolidBrush(color);
                g.DrawString(text,size==0?mono:Face(size,bold),brush,new RectangleF(x,y,w,h),format);
            }
            void Box(int x,int y,int w,int h,Color color,bool outline=false){
                using var brush=new SolidBrush(color);
                g.FillRectangle(brush,x,y,w,h);
                if(outline){using var line=new Pen(edge);g.DrawRectangle(line,x+.5f,y+.5f,w-1,h-1);}
            }
            void Icon(TraderQuote q,int x,int y,int size){
                if(q==null||!icons.TryGetValue(q,out var icon))return;
                g.DrawImage(icon,new Rectangle(x,y,size,size));
                using var line=new Pen(edge,1);
                g.DrawRectangle(line,x-1,y-1,size+1,size+1);
            }
            void Cash(int? value,int right,int center,Color color,int size=14,bool plus=false){
                if(value is not int p){TextAt("—",right-30,center-11,30,22,dim,size,false,true);return;}
                int d=size;
                var f=Face(size,true);
                void Part(int n,int index){
                    if(n==0&&p!=0)return;
                    right-=d;
                    var icon=CoinSprite(index,(int)Math.Round(d*factor*Unit));
                    g.DrawImage(icon,new Rectangle(right,center-d/2,d,d));
                    string s=n.ToString();
                    int width=(int)Math.Ceiling(g.MeasureString(s,f,200,format).Width);
                    right-=width+2;
                    TextAt(s,right-2,center-11,width+3,22,color,size,true,true);
                    right-=4;
                }
                Part(p%100,2);
                if(p>=100)Part(p/100%100,1);
                if(p>=10000)Part(p/10000,0);
                if(plus&&p>0)TextAt("+",right-12,center-11,14,22,color,size,false,true);
            }
            void RateIcon(int band,int x,int y){
                using var brush=new SolidBrush(band>0?green:band<0?red:amber);
                var previous=g.SmoothingMode;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(band==0)g.FillPolygon(brush,new Point[]{new(x,y-6),new(x+6,y),new(x,y+6),new(x-6,y)});
                else{
                    int sign=Math.Sign(band);
                    y+=sign*2*(Math.Abs(band)-1);
                    g.FillPolygon(brush,new Point[]{new(x-6,y+4*sign),new(x,y-3*sign),new(x+6,y+4*sign)});
                    using var stroke=new Pen(brush,1.4f);
                    for(int i=1;i<Math.Abs(band);i++){
                        y-=sign*4;
                        g.DrawLines(stroke,new Point[]{new(x-6,y+3*sign),new(x,y-3*sign),new(x+6,y+3*sign)});
                    }
                }
                g.SmoothingMode=previous;
            }
            void Tab(int x,int w,string name,bool on,int count,int sign){
                if(on){Box(x,1,w,Tabs-1,active);Box(x,1,3,Tabs-1,accent);}
                var color=on?accent:dim;
                using var pen=new Pen(color,1);
                int a=x+20,y=14+sign*5;
                g.DrawLines(pen,new Point[]{new(a-6,14),new(a-6,21),new(a+6,21),new(a+6,14)});
                g.DrawLine(pen,a,14-sign*4,a,y);
                g.DrawLines(pen,new Point[]{new(a-4,y-sign*4),new(a,y),new(a+4,y-sign*4)});
                TextAt(name,x+36,0,w-65,Tabs,color,13,true);
                TextAt(count.ToString(),x+w-31,0,25,Tabs,accent,12);
            }
            var shop=view.Shop;
            var here=ranks.FirstOrDefault(r=>r.Vendor==shop.Vendor);
            var best=ranks.FirstOrDefault();
            bool other=here!=null&&best.Rate>here.Rate;
            var chosen=Selection;
            bool unverified=!buying&&InStash&&(chosen==null||ranks.Length>=2&&StashMark(chosen)==MarkKind.Listed);
            var direct=DirectOffers;
            var itemBest=direct.FirstOrDefault();
            bool byItem=direct.Length>=2;
            bool betterItem=byItem&&itemBest.Copper>chosen.Copper;
            int height=HeightNeeded;
            Box(0,0,650,height,paper);
            Box(0,1,650,Tabs-1,field);
            Tab(0,160,InStash?"SELL STASH":"SELL ITEMS",!buying,sell.Length,-1);
            Tab(160,148,"BUY ITEMS",buying,stock.Length,1);
            TextAt("···",579,0,33,Tabs,dim,18,true);
            TextAt(folded?"+":"−",620,0,23,Tabs,accent,19);
            Box(0,Tabs,650,1,edge);
            int rank=here==null?0:1+ranks.Count(r=>r.Rate>here.Rate);
            int known=buying?stock.Count(q=>ChangeFor(q)!=null):0;
            int deals=buying?stock.Count(q=>Saving(q)>=threshold):0;
            var pending=PendingSellText;
            string title=here==null && pending!=null?pending:
                bag?.Source=="Screen"?(view.Feedback??"Checking prices…"):buying?(bag==null?"Reading shop prices…":
                Restocking?"Restocking · Waiting for new prices":
                bag.Restock==null?"Reading the restock timer…":
                quotes==null?"Loading your price history…":
                discounts?"Showing discounts only   ·   Show all  ›":
                deals>0?$"{deals} {(deals==1?"item":"items")} at least {threshold}% cheaper here   ·   Show deals  ›":
                known>0?$"No discounts of {threshold}% or more among matched items":
                "No earlier match at this rank. Check again after restock."):
                bag==null?view.Feedback??(InStash?"Reading stash…":"Reading inventory…"):
                here==null&&Restocking?"Restocking · Checking visible prices":
                here==null&&bag.Restock==null?"Reading the restock timer…":
                here==null&&bag.Restock<=marketTime.AddSeconds(5)?"Restocking · Checking visible prices":
                betterItem?$"{itemBest.Vendor} pays {itemBest.Difference(chosen.Copper.Value,false)} more":
                byItem?(direct[1].Copper==itemBest.Copper?"Joint highest offer for this item":"Sell here · Best offer for this item"):
                InStash&&chosen==null?ItemStatus():
                unverified?"Cannot verify the offer for this item":
                here==null&&chosen==null&&!bag.InventorySeen?(view.ScrollY==null?"Show the Items header to compare offers":"Checking inventory…"):
                here==null&&chosen==null?"Keep an item in your bag to compare offers":
                here==null&&chosen?.Name==null?"Hover this item to identify it":
                here==null&&chosen?.Copper is not >0?"Waiting for a readable price":
                here==null&&TraderBaseCopper(chosen.Name)==null?"Choose an item with a known base price":
                here==null?"Check this item at another trader before restock":
                ranks.Length<2?"Visit another trader to compare offers":
                other?$"{best.Vendor} {(best.Community?"may pay":"pays")} {best.DifferenceLabel(here,false)} more":
                ranks[1].Rate==here.Rate?"Joint highest rate   ·   "+shop.Vendor:
                "Sell here   ·   "+shop.Vendor+" pays the most";
            bool showPlayers=!buying&&!comparing&&PlayerCount>0;
            int? band=here?.Band??direct.FirstOrDefault(b=>b.Vendor==shop.Vendor)?.Band;
            bool arrow=Arrows&&!buying&&!unverified&&band.HasValue;
            if(arrow)RateIcon(band.Value,322,14);
            int lead=arrow?338:321;
            string sub=shop.Vendor+"   ·   Rep "+shop.Rank;
            if(expanded&&!buying&&!folded)sub+="   ·   Scanning paused";
            else if(bag?.Source=="Screen")sub+="   ·   Screen only";
            else if(Restocking)sub+="   ·   Restocking";
            else if(buying)sub+=$"   ·   {known}/{stock.Length} matched";
            else if(byItem)sub+=$"   ·   This item · {direct.Length} shops";
            else if(here==null&&arrow)sub+="   ·   This item";
            else if(!unverified&&ranks.Length>1)sub+=$"   ·   {rank} of {ranks.Length}"+(!other&&ranks.Any(r=>r.Community)?"   ·   Est.":"");
            TextAt(sub,lead,0,568-lead,Tabs,dim,12);
            if(showPlayers){
                if(!unverified&&!byItem && (here==null || ranks.Length<=1))title=pending??"Check this item at another trader";
                else if(!unverified&&!byItem&&!other)title=ranks[1].Rate==here.Rate?"Joint highest rate":"Sell here · Highest trader offer";
                var link=PlayerFilter;
                MarketIcon(g,link.X+5,Tabs+5,18);
                TextAt(playersOnly?"Show all items":PlayerCount==1?"1 item has a higher player offer":
                    $"{PlayerCount} items have higher player offers",link.X+29,Tabs,link.Width-43,Details-Tabs,playerBlue,12,true);
                TextAt(playersOnly?"×":"›",link.Right-14,Tabs-1,14,Details-Tabs,playerBlue,16,true);
            }
            int bx=comparing?525:553;
            if(!unverified&&(other||betterItem)&&!buying&&RateSource!=null){
                if(showPlayers){
                    TextAt(title,12,Tabs,PlayerFilter.X-19,15,ink,13,true);
                    TextAt(RateSource,12,Tabs+14,PlayerFilter.X-19,13,dim,11);
                }else{
                    TextAt(title,12,Tabs,279,Details-Tabs,ink,14,true);
                    TextAt(RateSource,293,Tabs,bx-310,Details-Tabs,dim,12,false,true);
                }
            }else TextAt(title,12,Tabs,(showPlayers?PlayerFilter.X:bx)-19,Details-Tabs,buying&&deals>0?green:ink,14,true);
            TextAt(buying?$"≥ {threshold}%  ⌄":comparing?"Back to items  ‹":"Compare  ›",bx,Tabs,637-bx,Details-Tabs,accent,13,true,true);
            if(!folded&&!comparing){
                using var glow=new LinearGradientBrush(new Rectangle(1,Details,648,Columns-Details),Hue(0x322f28),Hue(0x211f1d),6f);
                g.FillRectangle(glow,1,Details,648,Columns-Details);
                Box(1,Details,648,1,edge);
                if(chosen!=null){
                    Icon(chosen,13,Details+5,28);
                    var player=SelectedOffer;
                    int stop=637;
                    void Metric(string caption,int? amount,Color color,int width){
                        TextAt(caption,stop-width,Details+2,width,14,dim,0,false,true);
                        Cash(amount,stop,Details+26,color,13);
                        stop-=width+12;
                    }
                    if(player!=null){
                        MarketIcon(g,OrderButton.Left+8,Details+10,18);
                        Metric("TRADING POST ↗",player.Price,playerBlue,107);
                        stop=491;
                    }
                    var change=buying?ChangeFor(chosen):null;
                    if(change is BuyChange diff){
                        Metric(diff.Label,Math.Abs(diff.Difference),diff.Difference>0?green:diff.Difference<0?red:dim,130);
                        Metric("LAST HERE",diff.Previous,ink,108);
                    }
                    else if(betterItem)Metric(itemBest.Vendor.ToUpperInvariant(),itemBest.Copper,ink,108);
                    else if(!buying&&other&&!unverified)
                        Metric(best.Vendor.ToUpperInvariant(),best.Bid(chosen),ink,108);
                    Metric(buying?"ASK":"HERE",chosen.Copper,accent,108);
                    int width=stop-51;
                    TextAt(ItemLabel(chosen),51,Details+1,width,20,ink,14,true);
                    string note=chosen.Section=="Stash"?"Stash   ·   Grouped by item and offer":chosen.Section+"  /  "+chosen.Slot.ToString("00");
                    if(player!=null)note+=$"   ·   {player.Quantity} wanted";
                    else if(buying)note=change!=null?"Last recorded here at the same rank":
                        chosen.Name==null?"Hover in the shop to identify this item":
                        chosen.Copper is not >0?"Waiting for a readable price":
                        bag?.Restock==null||Restocking||quotes==null?"Waiting for a comparison":
                        known==0?"Prices are compared with your earlier visits to this trader":
                        "No matching price for this item at the same rank";
                    TextAt(note,51,Details+19,width,17,dim,11);
                }else TextAt(ItemStatus(),14,Details,500,Columns-Details,dim);
                Box(0,Columns,650,First-Columns,field);
                Box(0,Columns,650,1,edge);
                int qty=QuantityRight,offer=buying?402:other||playersOnly?488:626;
                TextAt("ITEM",14,Columns,220,First-Columns,dim,0);
                TextAt("QTY",qty-50,Columns,50,First-Columns,dim,0,false,true);
                TextAt(buying?"ASK":playersOnly?"BEST TRADER":"OFFER",offer-100,Columns,100,First-Columns,dim,0,false,true);
                if(buying)TextAt("LAST HERE",415,Columns,102,First-Columns,dim,0,false,true);
                if(playersOnly)TextAt("PLAYER BID",496,Columns,132,First-Columns,playerBlue,0,false,true);
                else if(buying||other)TextAt(buying?"CHANGE":"EXTRA AT "+best.Vendor.ToUpperInvariant(),496,Columns,132,First-Columns,dim,0,false,true);
            }
            if(!folded){
                if(comparing){
                    Box(1,Details,648,StartY-Details,field);
                    TextAt("TRADER",15,Details,282,StartY-Details,dim,0);
                    TextAt("VS. HERE",280,Details,145,StartY-Details,dim,0,false,true);
                    TextAt(chosen?.Name?.ToUpperInvariant()??"EST. BID",429,Details,198,StartY-Details,dim,0,false,true);
                }
                var clip=g.Save();
                g.SetClip(new Rectangle(1,StartY,648,BottomY-StartY),CombineMode.Intersect);
                for(int i=Offset;i<Rows;i++){
                    int y=StartY+(i-Offset)*LineH;
                    if(y>=BottomY)break;
                    var q=comparing?null:visibleRows[i];
                    bool sel=comparing?(byItem?direct[i].Vendor==shop.Vendor:ranks[i]==here):q==chosen;
                    if(sel){Box(1,y,637,LineH,active);Box(1,y,2,LineH,accent);if(!comparing)Box(636,y,2,LineH,accent);}
                    Box(0,y,639,1,Hue(0x312f2b));
                    if(comparing){
                        if(direct.Length>0){
                            var offerRow=direct[i];
                            if(Arrows&&offerRow.Band is int itemBand)RateIcon(itemBand,21,y+LineH/2);
                            TextAt((i+1)+"   "+offerRow.Vendor,Arrows?38:14,y,Arrows?240:258,LineH,sel?accent:ink);
                            TextAt(sel?"Here":offerRow.Difference(chosen.Copper.Value,true),283,y,142,LineH,
                                offerRow.Copper>chosen.Copper?green:dim,14,false,true);
                            Cash(offerRow.Copper,626,y+LineH/2,sel?accent:ink);
                            continue;
                        }
                        var t=ranks[i];
                        if(Arrows)RateIcon(t.Band,21,y+LineH/2);
                        TextAt((i+1)+"   "+t.Vendor+(t.Community?"  · est.":""),Arrows?38:14,y,Arrows?240:258,LineH,sel?accent:ink);
                        TextAt(sel?"Here":t.DifferenceLabel(here,true),283,y,142,LineH,t.Rate>here.Rate?green:dim,14,false,true);
                        Cash(sel?chosen?.Copper:unverified?null:t.Bid(chosen),626,y+LineH/2,sel?accent:ink);
                        continue;
                    }
                    int qty=QuantityRight,offer=buying?402:other||playersOnly?488:626;
                    TextAt(sel?"›":q.Section=="Stash"?"":q.Slot.ToString("00"),14,y,16,Line,sel?accent:dim,sel?17:0,sel);
                    Icon(q,34,y+3,20);
                    bool marked=showPlayers&&q.Name!=null&&players.ContainsKey(q.Name);
                    if(marked)MarketIcon(g,qty-86,y+4,18);
                    TextAt(ItemLabel(q),63,y,qty-(marked?153:129),Line,sel?accent:ink,14,sel);
                    TextAt(BadgeLabel(q),qty-58,y,58,Line,dim,13,false,true);
                    if(playersOnly){
                        Cash(playerBaselines[q.Name],offer,y+Line/2,ink);
                        Cash(players[q.Name].Price,626,y+Line/2,playerBlue);
                        continue;
                    }
                    Cash(q.Copper,offer,y+Line/2,ink);
                    if(buying){
                        var delta=ChangeFor(q);
                        Cash(delta?.Previous,517,y+Line/2,dim,13);
                        TextAt(delta?.Row??"—",523,y,103,Line,delta?.Difference>0?green:delta?.Difference<0?red:dim,13,true,true);
                    }else if(other&&(!InStash||StashMark(q)!=MarkKind.Listed)){
                        int? diff=best.Bid(q)-q.Copper;
                        if(diff==0)TextAt("Same",530,y,96,Line,dim,13,false,true);
                        else Cash(diff>=0?diff:null,626,y+Line/2,green,14,true);
                    }
                }
                if(Rows==0&&bag!=null && (comparing || pending==null))
                    TextAt(comparing?(pending??"No other current offer for this item"):ItemStatus(),14,StartY,600,40,dim);
                g.Restore(clip);
                if(ShowScale){
                    int y=Math.Min(BottomY,StartY+Rows*LineH+4);
                    Box(1,y,648,1,edge);
                    TextAt("OFFER RANGE",14,y,92,31,dim,0);
                    TextAt("Low",109,y,30,31,dim,12);
                    for(int step=-3;step<=3;step++)RateIcon(step,216+step*23,y+15);
                    TextAt("High",302,y,35,31,dim,12);
                    TextAt("% compared with "+shop.Vendor,342,y,284,31,dim,12,false,true);
                }
                if(MaxOffset>0){
                    Box(639,StartY,10,Track+8,field);
                    Box(641,ThumbTop,6,Thumb,Hue(0x776448));
                }
                if(!comparing){
                    int y=BottomY+6;
                    void Filter(int x,int w,string label,bool on=false){
                        Box(x,y,w,29,on?active:field,true);
                        TextAt(label,x+7,y,w-10,29,on?accent:ink,13);
                    }
                    if(!buying&&InStash)Filter(10,204,view.Stash.Status,true);
                    else if(!buying){
                        Filter(10,108,(Equipment?"− ":"+ ")+"Equipment · "+(bag?.Inventory.Count(q=>q.Section=="Equipment")??0),Equipment);
                        Filter(123,91,(Toolbelt?"− ":"+ ")+"Toolbelt · "+(bag?.Inventory.Count(q=>q.Section=="Toolbelt")??0),Toolbelt);
                    }
                    int x=buying?10:220;
                    Filter(x,521-x,search==""?"Find an item...":search);
                    Filter(526,114,sort switch{1=>"Highest price",2=>"Name A–Z",3=>"Biggest drop",4=>"Quantity",5=>"Last ask",_=>"Slot order"});
                    TextAt("⌄",621,y-3,18,29,dim,15,true);
                }
            }
            if(menu!=0){
                string[] options=menu switch{
                    1=>[!CanExpandSell?"Reading inventory…":expanded?"Dock Sell list":"Large Sell list",(InStash?"Stash · ":"Inventory · ")+(Symbols==0?"Symbols":Symbols==1?"Selection":"Off"),
                        "Trader arrows · "+(Arrows?"On":"Off"),"Only hints"],
                    2=>["≥ 5%","≥ 10%","≥ 15%","≥ 20%"],
                    _=>buying?["Slot order","Highest price","Name A–Z","Biggest drop"]:["Slot order","Highest price","Name A–Z"]};
                int x=menu==1?412:menu==2?550:471,y=menu==1?Tabs:menu==2?Details:height-Footer-options.Length*31;
                for(int i=0;i<options.Length;i++){
                    Box(x,y+i*31,640-x,31,field,true);
                    TextAt(options[i],x+10,y+i*31,626-x,31,ink,14);
                }
            }
            using var border=new Pen(edge);
            g.DrawRectangle(border,.5f,.5f,649,height-1);
            g.Restore(original);
        }
    }
}
