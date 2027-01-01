// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    sealed partial class TraderPanel {
        public static void CheckLingeringCard(){
            using var frame=new Bitmap(1820,720);
            var view=new TraderView(new("Shop",1,null,[]),[new(6,null,null,10,false)]);
            var slot=TraderSlot(1);
            int x=slot.Right,y=slot.Top;
            using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.FromArgb(40,40,40));
                g.FillRectangle(Brushes.Black,x+6,y-12,540,220);
                g.DrawLine(Pens.Gray,x+6,y-12,x+544,y-12);
            }
            if(!ShopCard(view,frame).IsEmpty)throw new Exception("Empty rule cut a shop hole");
            using(var g=Graphics.FromImage(frame)){
                g.FillRectangle(Brushes.Gray,x+40,y+26,70,12);
                g.FillRectangle(Brushes.White,x+40,y+60,95,16);
                g.DrawLine(Pens.Gray,x+6,y+200,x+544,y+200);
            }
            var card=ShopCard(view,frame);
            if(!card.Contains(x+30,y+175)||card.Bottom>y+210 || card.Left<x)
                throw new Exception($"Missing or oversized unhovered card {card}");
            using var p=new TraderPanel();
            var now=DateTimeOffset.UnixEpoch;
            p.Prepare(view,0,1,null,null,frame,null,now);
            var click=new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,365,12,0);
            p.OnMouseDown(click);
            if(p.buying)throw new Exception("Click through tooltip changed tab");
            using(var g=Graphics.FromImage(frame))g.Clear(Color.Black);
            if(!ShopCard(view,frame).IsEmpty)throw new Exception("Stale shop card");
            p.Prepare(view,0,1,null,null,frame,null,now);
            p.OnMouseDown(click);
            if(!p.buying)throw new Exception("Disappeared tooltip blocked Buy");
            Console.WriteLine("PASS lingering shop card without price, empty rule and disappearance");
        }

        public static void CheckScrolledSelection(){
            var now=DateTimeOffset.UnixEpoch.AddDays(1);
            var view=new TraderView(new TraderShop("Eloise",3,null,[]),[]);
            TraderBid item=new("Items",2,"Bag",1,100),gear=new("Equipment",2,"Purse",1,200),
                tool=new("Toolbelt",5,"Knife",1,300);
            using var p=new TraderPanel();
            void Read(int dy,params TraderBid[] bids){
                var frame=view with {ScrollY=dy,Bids=bids};
                for(int i=0;i<2;i++)p.Prepare(frame,0,1f,null,null,null,null,now);
            }
            void Pick(int index)=>p.HandleClick(120,First+index*Line+9);
            void Expect(TraderBid bid){
                var q=p.Selection;
                if(q?.Section!=bid?.Section||q?.Slot!=bid?.Slot||q?.Copper!=bid?.Copper)
                    throw new Exception($"Scroll {p.CurrentScroll} selected {q} instead of {bid}");
                if(bid==null && (p.PendingSellText!="Selected item out of view" || !p.ItemStatus().Contains("Scroll")))
                    throw new Exception("Offscreen selection presented as an empty list");
                if(bid!=null && p.PendingSellText!=null)throw new Exception("Status persisted after selection");
            }
            Read(0,item,gear,tool);
            p.HandleClick(60,p.FooterY);
            p.HandleClick(160,p.FooterY);
            Pick(1);
            Expect(tool);
            Read(64,item,gear);
            Expect(null);
            Read(478,item);
            Expect(null);
            Read(0,item,gear,tool with {Copper=350});
            Expect(tool with {Copper=350});
            Pick(0);
            Read(306,item,gear);
            Expect(gear);
            Read(307,item);
            Expect(null);
            Read(478,item);
            Pick(0);
            Read(0,item,gear,tool);
            Expect(item);
            p.HandleClick(60,p.FooterY);
            Expect(item);
            p.HandleClick(60,p.FooterY);
            Expect(item);
            Pick(0);
            Read(478,item);
            Read(0,item,tool);
            Expect(tool); // A visibly empty slot is no longer a pending selection.
            Console.WriteLine("PASS scrolled Sell selection, fresh prices, manual override and visible removal");
        }

        public static void CheckPendingSellSlot(){
            var now=DateTimeOffset.UnixEpoch.AddDays(1);
            var view=new TraderView(new TraderShop("Eloise",3,null,[]),[new(2,"Recipe",1,100,false)]);
            using var p=new TraderPanel();
            TraderBid item=new("Items",3,"Recipe",1,100);
            void Read(int dy,TraderBid current){
                var bids=Enumerable.Range(1,20).Select(i=>i==3?current:item with {Slot=i}).Where(b=>b!=null).ToArray();
                p.Prepare(view with {ScrollY=dy,Bids=bids},0,1f,null,null,null,null,now);
            }
            void Pending(){
                if(p.Selection!=null||p.DirectOffers.Length!=0||p.MarkCounts()[(int)MarkKind.Selected]!=0)
                    throw new Exception("Unconfirmed slot highlighted a different offer: "+p.Selection);
                if(p.visibleRows.Length==0 || p.PendingSellText!="Checking selected item…" ||
                    !p.ItemStatus().Contains("confirm"))throw new Exception("Missing pending title status");
            }
            Read(0,item);Read(0,item);
            p.HandleClick(120,103); // Identical titles and prices, sorted by name.
            p.HandleClick(120,First+2*Line+9);
            var closed=item with {Name=null};
            Read(478,item);Read(478,closed);
            Pending();
            p.HandleClick(200,12);
            if(p.Selection?.Section!="Stock" || p.PendingSellText!=null)throw new Exception("Pending Sell blocked Buy");
            p.HandleClick(80,12);
            Pending();
            Read(478,closed);
            if(p.Selection is not {Section:"Items",Slot:3,Name:null})throw new Exception("Lost slot on mouse-out");
            var fresh=item with {Name="Zinc",Copper=450};
            Read(0,closed);Read(0,fresh);
            Pending();
            Read(0,fresh);
            if(p.Selection is not {Slot:3,Name:"Zinc",Copper:450}||p.selected>=p.Offset+p.PageSize)
                throw new Exception("Fresh slot left the viewport");
            Read(0,closed);
            Pending();
            Read(0,null);
            if(p.Selection==null||p.Selection.Slot==3)throw new Exception("Sold slot stayed pending");
            Console.WriteLine("PASS timerless Sell across duplicate titles, hover, tabs, replacement and sale");
        }

        public static void CheckSelectionPixels(){
            var now=DateTimeOffset.UnixEpoch.AddDays(1);
            var view=new TraderView(new TraderShop("Eloise",3,null,[]),[new(2,"Recipe",1,100,false)]);
            TraderBid first=new("Items",1,"Recipe",1,100),item=first with {Slot=3},gear=item with {Section="Equipment"};
            foreach(var size in new[]{new Size(1680,1050),new Size(1920,1080),new Size(2560,1440),
                new Size(3440,1440),new Size(3840,2160),new Size(5120,2160)}){
                float zoom=DisplayScale(size);
                using var p=new TraderPanel();
                using var pixels=new Bitmap(size.Width,size.Height);
                using var g=Graphics.FromImage(pixels);
                void Read(int dy,TraderBid bid){
                    var frame=view with {ScrollY=dy,Bids=dy<=306?[first,bid,gear]:[first,bid]};
                    p.Prepare(frame,0,zoom,null,null,null,null,now);
                }
                void Pick(int index)=>p.HandleClick(120,First+index*Line+9);
                void Check(string section,int row){
                    g.Clear(Color.Transparent);
                    g.ResetTransform();
                    g.ScaleTransform(zoom,zoom);
                    p.DrawMarkers(g);
                    int dy=p.CurrentScroll.Value;
                    bool Pixel(float x,float y,Color color)=>pixels.GetPixel((int)(x*zoom),(int)(y*zoom)).ToArgb()==color.ToArgb();
                    bool Rim(int x,int y)=>Pixel(x-2,y,Color.FromArgb(255,230,165));
                    // Independent screen positions, including slot 3 in all three sections.
                    if(Rim(1526,480-dy+44)!=(section=="Equipment")||Rim(1526,723-dy+44)!=(section=="Items")||
                       Rim(1302,723-dy+44)||Rim(192,348)!=(section=="Stock")||
                       p.Selection?.Section!=section||p.Selection?.Slot!=(section==null?(int?)null:3))
                        throw new Exception($"Expected {section??"no selection"} at {size}, scroll {dy}, got {p.Selection}, Item 1 rim={Rim(1302,723-dy+44)}");
                    g.Clear(Color.Transparent);
                    p.PaintVizier(g);
                    if(p.comparing)return;
                    for(int i=0;i<p.visibleRows.Length;i++)
                        if(Pixel(7*Unit,(First+i*Line+12)*Unit,active)!=(i==row))
                            throw new Exception($"Wrong highlighted row {i} for {section} at {size}");
                }
                Read(0,item);Read(0,item);
                p.HandleClick(60,p.FooterY);
                Pick(0);
                Check("Equipment",0);
                p.HandleClick(550,40);
                if(!p.comparing)throw new Exception("Compare did not open");
                Read(306,item);Read(306,item);
                Check("Equipment",0);
                Read(478,item);Read(478,item);
                Check(null,-1);
                p.HandleClick(550,40);
                Pick(1);
                Check("Items",1);
                Read(0,item);Read(0,item);
                Check("Items",2);
                p.HandleClick(200,12);
                Check("Stock",0);
                p.HandleClick(80,12);
                Check("Items",2);
                var closed=item with {Name=null};
                Read(0,closed);
                Check(null,-1);
                Read(0,closed);
                Check("Items",2);
                Console.WriteLine($"PASS painted Sell, Compare, Buy and returning Sell at {size}");
            }
        }

        public static void CheckBuyTimerGap(){
            var now=DateTimeOffset.UtcNow;
            var empty=new TraderSnapshot(now,"Live","Example",2,now.AddMinutes(2),[],[]);
            var pending=empty with {InventorySeen=false};
            if(EmptyListStatus(true,null,null,1)!="No matching items" ||
               EmptyListStatus(false,null,null,0)!="Items header not detected" ||
               EmptyListStatus(false,pending,null,0)!="Items header not detected" ||
               EmptyListStatus(false,pending,0,0)!="Checking item prices…" ||
               EmptyListStatus(false,empty,0,0)!="No sell items detected" ||
               EmptyListStatus(false,empty,0,1)!="No matching items")
                throw new Exception("Trader status confused inventory visibility with filtering");
            var shop=new TraderShop("Dr. Lucien",3,TimeSpan.FromMinutes(8),[]);
            var first=new TraderView(shop,[new(0,"Old",1,101,false)]);
            foreach(var (origin,zoom) in new[]{(0,.75f),(0,.65625f),(1280,1f)}){
                using var p=new TraderPanel();
                p.Prepare(first,origin,zoom,null,null,null,null,now);
                p.OnMouseDown(new(System.Windows.Forms.MouseButtons.Left,1,(int)(220*Unit*zoom),(int)(14*Unit*zoom),0));
                var key=p.RememberBuy(500)??throw new Exception("Lost first Buy click");
                p.OnVisibleChanged(EventArgs.Empty); // Hidden, no desktop window.
                Action<TraderPanel> resume=null;
                bool Wait(TraderShop header,long tick)=>p.WaitForBuyTimer(header,origin,zoom,now,tick,ref resume);
                var noTimer=shop with {Remaining=null};
                foreach(var invalid in new[]{shop with {Vendor="Louis"},shop with {Rank=1},
                    shop with {Remaining=TimeSpan.Zero},shop with {Remaining=TimeSpan.FromMinutes(9)}}){
                    p.TrackBuyRecovery(key);
                    if(!Wait(noTimer,600)||Wait(invalid,700)||Wait(shop,800)||resume!=null)
                        throw new Exception("Buy crossed a different header or restock");
                }
                p.TrackBuyRecovery(key);
                if(!Wait(noTimer,600)||Wait(noTimer,key.Deadline+1)||Wait(shop,key.Deadline+2)||resume!=null)
                    throw new Exception("Buy recovery extended its deadline");
                p.TrackBuyRecovery(key);
                if(!Wait(noTimer,600)||!Wait(noTimer,700)||resume!=null||Wait(shop,800)||resume==null)
                    throw new Exception("Missing timer consumed the Buy click");
                p.Prepare(first with {Rows=[new(2,"Current",1,201,false)]},origin,zoom,null,null,null,null,now);
                resume(p);
                if(!p.buying||p.SelectedName!="Current")throw new Exception("Buy reused an old offer");
            }
            Console.WriteLine("PASS first Buy click, missing timer, fresh stock, header and deadline guards");
        }
    }

    public static int CheckTraderSelection(){
        TraderPanel.CheckLingeringCard();
        TraderPanel.CheckBuyTimerGap();
        TraderPanel.CheckScrolledSelection();
        TraderPanel.CheckPendingSellSlot();
        TraderPanel.CheckSelectionPixels();
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var view=new TraderView(new TraderShop("Eloise",3,TimeSpan.FromMinutes(8),[]),[]);
        foreach(bool buy in new[]{false,true}){
            int count=buy?12:35;
            var rows=Enumerable.Range(0,count).Select(i=>new TraderQuote(buy?"Stock":"Items",
                1+i*(buy?2:1),i==0?null:$"Item {i:00}",1,100+i)).ToArray();
            using var panel=new TraderPanel();
            void Scan(string title){
                var list=rows.ToArray();
                list[0]=list[0] with {Name=title,TooltipOnly=title!=null};
                var snapshot=new TraderSnapshot(now,"Live","Eloise",3,now.AddMinutes(8),
                    buy?[]:list,buy?list:[]);
                panel.ExpireLateTitles(snapshot);
                panel.Prepare(view,0,1f,snapshot,null,null,null,now);
            }
            Scan(null);
            if(buy)panel.HandleClick(200,12);
            panel.HandleClick(120,103); // Sort by name, unknown title first.
            panel.HandleClick(120,125); // Select the unresolved slot.
            Scan("Zinc");
            if(panel.SelectedName!="Zinc")throw new Exception("Selection changed after hover");
            panel.HandleClick(120,panel.FooterY-32); // Last visible row.
            if(panel.SelectedName!="Zinc")throw new Exception("Resolved title left the viewport");
            panel.HandleClick(630,12); // Retract while folded, then reopen.
            Scan(null);
            panel.HandleClick(630,12);
            panel.HandleClick(120,125);
            if(panel.SelectedName!=null)throw new Exception("Retracted title left the viewport");
            panel.HandleClick(643,panel.FooterY-26); // Intentionally scroll away.
            Scan("Amber");
            panel.HandleClick(120,panel.FooterY-32);
            if(panel.SelectedName!=rows[^1].Name)throw new Exception("A scan undid manual scrolling");
        }
        Console.WriteLine("PASS Buy and Sell selection across title resolution, retraction and manual scrolling");
        return 0;
    }
}
