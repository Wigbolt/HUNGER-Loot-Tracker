// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using static MarketRules;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    sealed partial class TradePanel {
        public static void CheckOrderBounds(){
            var now=DateTimeOffset.UnixEpoch;
            var first=new Bid("Heavy Ammunition",201,10,now.AddMinutes(2),now);
            if(BestBid([first],200,now).best?.Price!=201 || QuoteOrders([first],"buy",10)!=(10,2010))
                throw new Exception("Per-unit bid and order total");
            if(BestBid([first with {Count=0},first with {Quantity=0},first with {Expires=now}],200,now)!=default ||
               QuoteOrders([first with {Quantity=-1},first],"buy",10)!=(10,2010))
                throw new Exception("Invalid or expired bid");
            var large=first with {Quantity=int.MaxValue,Price=int.MaxValue,Count=int.MaxValue};
            Bid[] levels=[large,large with {Price=int.MaxValue-1},large with {Price=int.MaxValue-2}];
            long two=2L*int.MaxValue;
            if(QuoteOrders(levels,"buy",two)!=(two,(two-1)*int.MaxValue) ||
               QuoteOrders(levels,"buy",two+int.MaxValue)!=default)
                throw new Exception("Market total overflow");
            if(OrderCount([large,first])!=1L+int.MaxValue || BestBid([large,first],200,now)!=default)
                throw new Exception("Market order count overflow");
        }
        public void CheckRoute(string item){
            if(item==null){
                if(focusedItem!=null || names.Length!=2 || chosen==null)throw new Exception("Global F7");
            }else{
                Filter("sell");
                if(focusedItem!=item || selected!=item || chosen!=null)throw new Exception("Empty item F7");
                Filter("");
                if(selected!=item || levels.Length!=0)throw new Exception("Empty item refresh");
            }
        }
        public void CheckQuantity(){
            if(quantity!=1 || available!=2221)throw new Exception("Initial quantity");
            var track=SliderTrack;
            var p=new Point(track.Left+7,track.Top+track.Height/2);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
            OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,track.Right,p.Y,0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,track.Right,p.Y,0));
            if(quantity!=2221)throw new Exception("Drag to maximum");
            SetQuantity(299);
            OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,p.X,p.Y,120));
            Reload();
            if(quantity!=300 || QuoteOrders(levels,"buy",quantity)!=(300,30000))throw new Exception("300 units");
            SetQuantity(1000);
            if(QuoteOrders(levels,"buy",quantity)!=(1000,99870))throw new Exception("Price break");
            SetQuantity(300);
        }
        public bool Preview300(){
            if(available<300)return false;
            SetQuantity(300);
            return true;
        }
        public void CheckTrading(){
            Size=new(950,760);
            var sample=chosen;
            var combined=new[]{sample with{Price=41000},sample with{Price=40000,Quantity=3,Count=2},
                sample with{Price=0,Quantity=40},sample with{Side="sell",Price=50000}};
            if(QuoteOrders(combined,"buy")!=(1,41000) || QuoteOrders(combined,"buy",2)!=(2,81000))
                throw new Exception("Default and partial fills");
            var estimate=QuoteOrders(combined,"buy",4);
            if(estimate!=(4,161000) || estimate.total-estimate.units*8212!=128152 ||
                QuoteOrders(combined,"sell")!=(1,50000))throw new Exception("Market depth estimate");
            if(QuoteOrders(new[]{sample with{Price=50000,Quantity=100000}},"buy",100000).total!=5000000000L)
                throw new Exception("Order book overflow");
            foreach(string name in new[]{"Frey - War Axe","Basilisk - Rapier","Baton - Mace","Bavarian Standard - Louisville"}){
                if(PreviewBytes(name)==null || MarketVendor(name)==null)throw new Exception("Skin market data "+name);
            }
            using var frame=new Bitmap(Width,Height);
            DrawToBitmap(frame,ClientRectangle);
            if(selected!="Key" || chosen?.Price!=41000 || levels.Length!=3 || names.Length!=1 || focusedItem!="Key")
                throw new Exception("F7 selection and buy/sell ordering");
            var url=CompanionLink(chosen);
            if(url!=TradeUrl+"?tab=sell&item=ID_Key_U_Undercroft")throw new Exception("Buyer URL");
            SetQuantity(2);
            Filter("sell");
            if(quantity!=1 || SliderH!=0)throw new Exception("Side change or single unit");
            if(chosen?.Price!=53000 || CompanionLink(chosen)!=TradeUrl+"?tab=buy&item=ID_Key_U_Undercroft")
                throw new Exception("Seller URL");
            Filter("");
            AllItems();
            if(focusedItem!=null || names.Length!=2)throw new Exception("Return to market");
            if(orderCount!=4)throw new Exception("Market total includes expired offers");
            Filter("sell");
            if(orderCount!=1 || byName["Key"].Count()!=1)throw new Exception("Seller totals");
            Filter("");
            query.Text="Key";
            if(orderCount!=3 || names.Length!=1)throw new Exception("Filtered totals");
            foreach(var size in new[]{new Size(600,526),new Size(960,540),new Size(1050,590),new Size(1158,650),new Size(950,760),new Size(1200,674),new Size(1600,898)}){
                Size=size;
                using var preview=new Bitmap(Width,Height);
                DrawToBitmap(preview,ClientRectangle);
                if(LevelY+LevelH*LevelCount+SummaryGap>SliderRow.Top || TotalY+TotalH>Height)throw new Exception("Market rows overlap actions");
                var action=hits.Single(h=>h.rect.Top>=TotalY && h.rect.Left>Split);
                if(action.rect.Bottom>BottomY || action.rect.Right>Width-Pad ||
                    (StackAction && action.rect.Top<TotalY+60))throw new Exception("Companion button outside summary");
            }
            query.Text="nothing";
            if(chosen!=null || levels.Length!=0)throw new Exception("Stale search result");
            query.Clear();
            if(chosen==null)throw new Exception("Search reset");
            owner.marketSnapshot.Clear();
            Reload();
            if(chosen!=null || levels.Length!=0)throw new Exception("Expired level");
        }
    }
    static void CheckWithdrawnBid(){
        var now=DateTimeOffset.UnixEpoch;
        var visit=new TraderSnapshot(now,"Live","Louis",1,now.AddHours(1),[
            new("Items",1,"Bronze Key",5,460),new("Items",2,"Silver Key",1,1260),new("Items",3,"Gold Key",1,2560)],[]);
        var board=new BestQuotes();
        board.Add(visit);
        board.Add(visit with {Vendor="Eloise"});
        var shop=new TraderView(new("Louis",1,TimeSpan.FromHours(1),[]),[]);
        var bid=new Bid("Bronze Key",700,1,now.AddMinutes(2),now);
        var market=new Dictionary<string,List<Bid>>{{bid.Name,[bid,bid with {Price=900,Count=0}]}};
        using var panel=new TraderPanel();
        bool Read(double seconds)=>panel.Prepare(shop,0,1,visit,board,null,null,now.AddSeconds(seconds),market);
        Read(0);
        if(panel.SelectedOffer!=bid)throw new Exception("Expected initial Trading Post bid");
        market.Clear(); // MarketSync clears the existing snapshot on rejection.
        Read(1);
        if(panel.SelectedOffer!=null||panel.PlayerCount!=0)throw new Exception("Cleared Trading Post bid still displayed");
        if(Read(2))throw new Exception("Empty book refreshed without a change");
        var delayed=bid with {Captured=now.AddSeconds(4)};
        market=new(){{bid.Name,[delayed]}};
        Read(3);
        if(panel.PlayerCount!=0 || !Read(9) || panel.SelectedOffer!=delayed)
            throw new Exception("Future bid missing five seconds after activation");
        var higher=bid with {Price=900,Captured=now.AddSeconds(11.5),Expires=now.AddSeconds(13)};
        market[bid.Name].Add(higher);
        Read(10);
        Read(11.25);
        if(panel.SelectedOffer!=delayed || !Read(11.5) || panel.SelectedOffer!=higher || Read(11.75))
            throw new Exception("Appended bid did not replace the lower bid exactly at capture");
        if(!Read(13) || panel.SelectedOffer!=delayed)throw new Exception("Lost lower bid at expiry");
        panel.HandleClick(100,150); // Select the second inventory row in the offline panel.
        var silver=bid with {Name="Silver Key",Price=1800,Captured=now.AddSeconds(16)};
        market=new(){{bid.Name,[delayed]},{silver.Name,[silver]}};
        Read(14);
        if(panel.SelectedName!=silver.Name || panel.SelectedOffer!=null || Read(15) ||
           !Read(16) || panel.SelectedOffer!=silver || panel.PlayerCount!=2 || Read(17))
            throw new Exception("Market refresh lost selection or redrew an unchanged book");
    }
    static void CheckTradingPost(){
        CheckWithdrawnBid();
        TradePanel.CheckOrderBounds();
        if(BidPremium(201,200)!="<1%"||BidPremium(202,200)!="+1%")throw new Exception("Half-percent bid premium");
        using var owner=new PreviewLauncher();
        var now=DateTimeOffset.UtcNow;
        var key=new Bid("Key",41000,1,now.AddMinutes(20),now,1,"ID_Key_U_Undercroft");
        owner.marketSnapshot=new(){
            ["Key"]=new(){key,key with{Price=32000},key with{Side="sell",Price=53000},
                key with{Expires=now.AddMinutes(-1),Price=99999}},
            ["Flour"]=new(){key with{Name="Flour",ItemId="Other",Price=0}}
        };
        using(var global=new TradePanel(owner,null,true))global.CheckRoute(null);
        using(var empty=new TradePanel(owner,"Missing",true))empty.CheckRoute("Missing");
        if(Environment.GetEnvironmentVariable("BUDDY_PREVIEW") is string folder){
            owner.marketSnapshot["Heavy Ammunition"]=new(){key with{Name="Heavy Ammunition",Quantity=987,Price=100},key with{Name="Heavy Ammunition",Quantity=1234,Price=90}};
            foreach(int width in new[]{600,1600}){
                using var panelTest=new TradePanel(owner,"Heavy Ammunition",width>600){Size=new Size(width,width==600?526:898)};
                using var image=new Bitmap(width,panelTest.Height);
                panelTest.CheckQuantity();
                panelTest.DrawToBitmap(image,panelTest.ClientRectangle);
                image.Save(System.IO.Path.Combine(folder,"Quantity-"+width+".png"));
            }
            owner.marketSnapshot.Remove("Heavy Ammunition");
        }
        using var panel=new TradePanel(owner,"Key",true);
        using var book=new RecipeBook(null,trade:panel);
        panel.Dock=DockStyle.None;
        panel.CheckTrading();
        Console.WriteLine("PASS F7 selection, side-specific URLs, search, expiry and refresh");
    }
}
