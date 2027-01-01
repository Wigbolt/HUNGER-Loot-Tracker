// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

partial class Loot {
    static void CheckShop(bool valid,string reason){
        if(!valid)throw new Exception("Shop offers: "+reason);
    }

    internal static void CheckShopOffers(string previews){
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Init();
        var folder=Directory.CreateTempSubdirectory("buddy-shop-");
        var priorCharacters=characters;
        try{
            characters=CharacterProfiles.Load(Path.Combine(folder.FullName,"profile")).Add("Hugo");
            var clock=new SyncClock();
            long now=clock.GetUtcNow().ToUnixTimeSeconds();
            var wire=new PilotFixture();
            using var client=new TraderPilot(folder.FullName,new HttpClient(wire),clock);
            using var view=new PreviewLauncher{Opacity=0,ShowInTaskbar=false,pilot=client};
            try{
                view.Show();
                view.ClientSize=new Size(826,572);
                view.atlasMenu[8].PerformClick();
                CheckShop(view.page==ShopOffersPage && view.AtlasLinkSelected(8) && view.atlasShopOffers is {Visible:true},
                    "launcher link must open the embedded page");
                CheckShop(view.atlasMenu[7].Bottom<view.atlasMenu[8].Top && view.atlasMenu[8].Bottom<view.atlasMenu[6].Top,
                    "sidebar order");
                CheckShop(client.Mode==0 && wire.Reads==0,"opening with community prices off made a request");
                view.atlasShopOffers.CheckShopStates(view,client,clock,wire,now,previews);
            }finally{
                view.pilot=null;
                view.Close();
            }
        }finally{
            characters=priorCharacters;
            folder.Delete(true);
        }
        Console.WriteLine("PASS Shop offers roster, ranks, item variants, keyboard search, restock, offline cache, scroll, and layout");
    }

    sealed partial class ShopOffersPanel {
        public void CheckShopStates(Loot view,TraderPilot client,SyncClock clock,PilotFixture wire,long started,string previews){
            CheckShop(emptyTitle.Text=="Community prices are off" && traders.Items.Count==19 && offers.Items.Count==0,
                "disabled state must keep the roster, with no offers");
            client.Configure(1);
            UpdateOffers([],client.ReadState,started);
            CheckShop(EmptyMessage().Title=="Syncing community prices","loading state");

            const string longItem="A Miner’s Guide to Lead: Sombre Forest";
            var items=new[]{"Bag of Maratha",longItem,"Drooler Jaw","Gold Key","Thin Mead",
                "Cloth Armour Plate","Leather Armour Plate","Thin Gruel"};
            CheckShop(items.All(names.ContainsValue),"fixture names must resolve through the catalog");
            PilotAsk Ask(string name,int? badge,int copper,int votes)=>new(PilotItem(name),badge,copper,votes);
            PilotResult Row(string trader,int rep,int seconds,params PilotAsk[] asks)=>
                new(trader,rep,started+seconds,104,4,asks);
            var gold=Ask("Gold Key",5,2337,9);
            var variants=new[]{gold,Ask("Gold Key",12,10_000_000,10)};
            var visible=items.Select((name,i)=>name=="Gold Key"?gold:
                Ask(name,i%2==0?null:i+1,i==6?9_999_999:4321+i*190,2+i)).ToArray();
            var data=new[]{
                Row("Piro",1,90,gold),Row("Eloise",1,2200,variants),Row("Louis",1,2300),
                Row("Invented Trader",1,50,gold),Row("Reynauld",2,1900,gold),
                Row("Eloise",3,508,visible),Row("Claude",3,688,gold),Row("Piro",3,808,Ask("Thin Mead",null,52,2)),
                Row("Doctor Lucien Moreau",3,1080,Ask("Thin Gruel",2,223,2)),Row("Reynauld",3,1288),
                Row("Louis",3,1400),Row("Mr Sweet",3,1500),Row("Henriette",3,1600),Row("Grillard",3,2000),
                Row("Hector",3,39*3600+6*60+32),Row("White Hat Crone",3,536,visible[..3]),
                Row("Voyant the Rifleman",4,2300,Ask("Cloth Armour Plate",null,1288,3))
            };
            CheckShop(NextShopReset(data,1,started)=="1:30" && NextShopReset(data,3,started)=="8:28" &&
                NextShopReset(data,1,started+85)=="35:15" && NextShopReset(data,1,started+2300)=="",
                "sidebar uses the earliest valid reset for the selected rank and expires old timers");
            wire.Response=JsonSerializer.Serialize(data,JsonSerializerOptions.Web);
            ReadOffers();
            CheckShop(client.ReadState==CommunityReadState.Current && wire.Reads==1 && wire.Writes==0,
                "launching uses only the existing read path");
            CheckShop(selected.Vendor=="Piro" && shown[0].Vendor=="Piro" && shown[1].Vendor=="Eloise" && shown[2].Vendor=="Louis" &&
                shown.Length==19 && shown.All(trader=>trader.Vendor!="Invented Trader"),"canonical active roster order");
            CheckShop(shown.Single(trader=>trader.Vendor=="Louis") is {Until:not null,Offers.Length:0},
                "confirmed reset without buy offers");
            CheckShop(shown.Single(trader=>trader.Vendor=="Piro").Offers is [{Name:"Gold Key",Badge:5,Copper:2337,Votes:9}],
                "preserve confirmed price and evidence");
            CheckShop(selected.Offers[0].ToString().Contains(", 9 reports,") &&
                (selected.Offers[0] with { Votes=1 }).ToString().Contains(", 1 report,"),
                "announce report counts in singular and plural");
            Pick("Eloise");
            CheckShop(selected.Offers.Length==2 && selected.Offers[0].Badge!=selected.Offers[1].Badge,"distinct badges");
            offers.Focus();
            offers.SelectedIndex=1;
            UpdateOffers([Row("Eloise",1,2201,visible[0],gold,variants[1] with {Copper=42})],client.ReadState,started);
            CheckShop(offers.Focused && offers.SelectedItem is ShopOffer {Name:"Gold Key",Badge:12,Copper:42},
                "refresh keeps the focused badge across insertions and price changes");
            UpdateOffers([Row("Eloise",1,2201,visible[0],gold,visible[2])],client.ReadState,started);
            CheckShop(offers.SelectedIndex==-1,"a withdrawn offer must not select its replacement");
            UpdateOffers(client.Prices,client.ReadState,started);
            CheckShop(ShortClock(57)=="57s" && ShortClock(754)=="12:34" && LongClock(754)=="00:12:34",
                "short and full countdowns");

            ranks[2].PerformClick();
            CheckShop(rank==3 && ranks[2].Checked && selected.Vendor=="Eloise" && offers.Items.Count==8,
                "rank change retained the selected trader");
            CheckShop(view.railClock=="8:28","sidebar clock follows the selected rank immediately");
            CheckSwitchPainting(view,previews);
            var longRow=offers.GetItemRectangle(1);
            SetOfferTip(OfferHintAt(new Point(longRow.Left+1,longRow.Top+1)));
            CheckShop(offerTip.GetToolTip(offers)==longItem,"clipped offer exposes its full name at minimum size");
            SetOfferTip(null);
            CheckShop(queryHint.Text=="Search items" && query.AccessibleName==SearchHint,
                "shortened visual search cue keeps its full accessible name");
            query.Text="   gOlD KeY ";
            CheckShop(selected.Vendor=="Eloise" && shown.Length==2 && offers.Items.Count==1,"search across traders at Rep 3");
            Pick("Claude");
            ranks[1].PerformClick();
            CheckShop(query.Text=="   gOlD KeY " && selected.Vendor=="Reynauld" && offers.Items.Count==1,
                "search survives changing reputation");
            Press(query,Keys.Escape);
            CheckShop(term.Length==0 && selected.Vendor=="Eloise" && shown.Length==19,"clearing search restored the prior trader");
            query.Text="unlisted item";
            CheckShop(selected==null && shown.Length==0 && offers.Items.Count==0 && EmptyMessage().Title=="No matching items",
                "unmatched item empty state");
            query.Clear();
            query.Focus();
            CheckShop(SelectNextControl(query,true,true,false,false) && ranks[1].Focused && rank==2,
                "Tab enters the reputation group at the current rank");
            CheckShop(SelectNextControl(ranks[1],true,true,false,false) && traders.Focused && rank==2,
                "Tab leaves reputation unchanged and moves to traders");
            CheckShop(SelectNextControl(traders,false,true,false,false) && ranks[1].Focused && rank==2,
                "Shift+Tab returns to the current rank without changing it");
            Press(ranks[1],Keys.Right);
            CheckShop(rank==3 && ranks[2].Checked,"keyboard reputation change");
            Pick("Reynauld");
            CheckShop(offers.Items.Count==0 && EmptyMessage().Title=="No confirmed offers","unobserved offers state");

            Pick("Eloise");
            AtlasTestMessage(traders.Handle,0x20A,(IntPtr)(-120<<16),IntPtr.Zero);
            CheckShop(SystemInformation.MouseWheelScrollLines==0 || traders.TopIndex>0,"wheel scrolls the trader list");
            AtlasTestMessage(offers.Handle,0x100,(IntPtr)Keys.End,IntPtr.Zero);
            CheckShop(offers.SelectedIndex==offers.Items.Count-1 && offers.TopIndex>0,"keyboard scrolls the offer list");
            traders.TopIndex=7;
            offers.TopIndex=3;
            int left=traders.TopIndex,right=offers.TopIndex;
            CheckShop(left>0 && right>0,"minimum size needs independent scrolling");
            UpdateOffers(client.Prices.ToArray(),client.ReadState,started+12);
            CheckShop(traders.TopIndex==left && offers.TopIndex==right,"snapshots must preserve scroll in the same restock");
            view.atlasMenu[7].PerformClick();
            CheckShop(!Visible && view.atlasStorage.Visible,"moving to the stash hides Shop offers");
            view.atlasMenu[8].PerformClick();
            CheckShop(Visible && rank==3 && selected.Vendor=="Eloise" && traders.TopIndex==left &&
                offers.TopIndex==right,"retained state when returning from another launcher tool");

            CheckRankScroll();
            CheckGeometry(view,previews);
            ranks[0].PerformClick();
            query.Text="Gold Key";
            Pick("Piro");
            UpdateOffers(client.Prices,client.ReadState,started+87);
            CheckShop(shown.All(trader=>trader.Vendor!="Piro") && selected.Vendor=="Eloise","restock guard removed expired matches");
            query.Clear();
            CheckShop(shown.Single(trader=>trader.Vendor=="Piro") is {Until:null,Offers.Length:0},
                "expired snapshot must leave an unknown deadline and no offers");

            clock.Advance(301);
            wire.Offline=true;
            ReadOffers();
            CheckShop(client.ReadState==CommunityReadState.Offline && status.Text.Contains("saved") && offers.Items.Count==2,
                "connection failure keeps usable cached offers");
            var resetOnly=new[]{Row("Louis",1,400)};
            UpdateOffers(resetOnly,client.ReadState,started+301);
            Pick("Louis");
            CheckShop(selected.Until.HasValue && status.Text.Contains("saved reset") &&
                emptyTitle.Text=="Could not sync community prices","offline reset is labeled without suggesting cached offers");
            UpdateOffers(resetOnly,client.ReadState,started+395);
            CheckShop(!selected.Until.HasValue && status.Text.Length==0,"expired reset removes the cache notice");
            clock.Advance(7200);
            ReadOffers();
            CheckShop(client.ReadState==CommunityReadState.Offline && offers.Items.Count==0 &&
                EmptyMessage().Title=="Could not sync community prices","offline cache expiration");
            client.Configure(0);
            ReadOffers();
            CheckShop(emptyTitle.Text=="Community prices are off" && client.Prices.Length==0 && wire.Writes==0,
                "turning off community prices clears the page");
        }

        void CheckSwitchPainting(Loot view,string previews){
            var size=view.ClientSize;
            view.ClientSize=new Size(1254,900);
            using var frame=new Bitmap(Width,Height);
            DrawToBitmap(frame,new Rectangle(Point.Empty,frame.Size));
            var pageDamage=new List<Rectangle>();
            var cardDamage=new List<Rectangle>();
            void RecordPage(object sender,InvalidateEventArgs e)=>pageDamage.Add(e.InvalidRect);
            void RecordCards(object sender,InvalidateEventArgs e)=>cardDamage.Add(e.InvalidRect);
            var oldFooter=foot;
            Invalidated+=RecordPage;
            traders.Invalidated+=RecordCards;
            try{
                int eloise=traders.SelectedIndex;
                Pick("Hector");
                CheckShop(offers.Items.Count==0 && selected.Until.HasValue && emptyTitle.Visible,
                    "Hector has a reported reset and no confirmed buy items");
                CheckShop(ResetCaption(selected)=="Reported reset in" && ShortClock(140792)=="1d 15h" &&
                    LongClock(140792)=="1d 15:06:32" && ShortClock(3660)=="1h 01m",
                    "reported resets distinguish missing offers and long durations");
                CheckShop(cardDamage.Any(r=>r.Contains(traders.GetItemRectangle(eloise))) &&
                    cardDamage.Any(r=>r.Contains(traders.GetItemRectangle(traders.SelectedIndex))),
                    "trader switch invalidates old and new highlight immediately");
                CheckClearedFooter(frame,pageDamage,oldFooter,"eight offers to Hector");
                if(previews!=null)SaveAtlasFrame(view,previews,"shop-hector-1254");
                oldFooter=foot;
                pageDamage.Clear();
                Pick("White Hat Crone");
                CheckShop(offers.Items.Count==3 && !emptyTitle.Visible,"show only the three offers for White Hat Crone");
                CheckClearedFooter(frame,pageDamage,oldFooter,"Hector to three offers");
                if(previews!=null)SaveAtlasFrame(view,previews,"shop-crone-1254");
                CheckShop(traders.Focus() && traders.Focused,"trader countdown fixture needs real list focus");
                int top=traders.TopIndex, current=traders.SelectedIndex;
                var hovered=traders.GetItemRectangle(current);
                var mouse=(IntPtr)(((hovered.Top+hovered.Height/2)<<16)+16);
                AtlasTestMessage(traders.Handle,0x200,IntPtr.Zero,mouse);
                AtlasTestMessage(traders.Handle,0x2a1,IntPtr.Zero,mouse);
                traders.Update();
                offers.Update();
                Update();
                using var cardPaint=new EraseProbe(traders);
                using var headerPaint=new EraseProbe(this);
                int rowPaints=0;
                void CountTraderPaint(object sender,DrawItemEventArgs e)=>rowPaints++;
                traders.DrawItem+=CountTraderPaint;
                try{
                    UpdateOffers(prices,readState,now+1);
                    CheckShop(!GetUpdateRect(traders.Handle,out _,false),"timer must not invalidate the focused trader list");
                    traders.Update();
                }finally{traders.DrawItem-=CountTraderPaint;}
                CheckShop(traders.TopIndex==top && traders.SelectedIndex==current && offers.Items.Count==3,
                    "timer tick preserves scroll, selection and offers");
                CheckShop(GetUpdateRect(Handle,out var right,false) &&
                    ResetDigits().Contains(Rectangle.FromLTRB(right.left,right.top,right.right,right.bottom)) &&
                    !GetUpdateRect(offers.Handle,out _,false),"header timer damage is restricted to clock digits");
                Update();
                CheckShop(rowPaints==0 && traders.Focused,"timer must preserve focus without drawing native list rows");
                CheckShop(cardPaint.Count==0 && headerPaint.Count==0,"countdown repaint must not erase the background");
            }finally{
                traders.Invalidated-=RecordCards;
                Invalidated-=RecordPage;
                view.ClientSize=size;
                Pick("Eloise");
            }
        }

        [DllImport("user32.dll")]
        static extern bool GetUpdateRect(IntPtr window,out NativeRect bounds,bool erase);

        sealed class EraseProbe:NativeWindow,IDisposable {
            public int Count{get;private set;}
            public EraseProbe(Control control)=>AssignHandle(control.Handle);
            protected override void WndProc(ref Message message){
                if(message.Msg==0x14)Count++;
                base.WndProc(ref message);
            }
            public void Dispose()=>ReleaseHandle();
        }

        void CheckRankScroll(){
            var baseline=prices;
            var eloise=prices.Single(row=>row.Vendor=="Eloise" && row.Rank==3);
            UpdateOffers([..prices,eloise with {Rank=2}],readState,now);
            Pick("Eloise");
            traders.ScrollTo(7);
            offers.ScrollTo(2);
            int left=traders.TopIndex,right=offers.TopIndex;
            CheckShop(left>0 && right>0,"fixture must scroll both lists");
            foreach(int rep in new[]{2,3,2,3}){
                ranks[rep-1].PerformClick();
                CheckShop(rank==rep && selected.Vendor=="Eloise" && traders.TopIndex==left && offers.TopIndex==right &&
                    traderScroll.first==left && offerScroll.first==right &&
                    traderScroll.first<=traderScroll.total-traderScroll.capacity && offerScroll.first<=offerScroll.total-offerScroll.capacity,
                    "reputation changes keep both scrollbar thumbs in range without resetting the viewport");
            }
            UpdateOffers(baseline,readState,now);
        }

        void CheckClearedFooter(Bitmap frame,List<Rectangle> invalidated,Rectangle previous,string scenario){
            var pixel=new Point(previous.Left+8,previous.Bottom-5);
            CheckShop(panel.Bottom<=pixel.Y && frame.GetPixel(pixel.X,pixel.Y).ToArgb()!=Ink.ToArgb(),
                "fixture must have a painted footer beyond the smaller panel, "+scenario);
            // Apply just the invalidated pixels over the existing frame, as on an incremental window paint.
            using var g=Graphics.FromImage(frame);
            foreach(var rect in invalidated){
                g.SetClip(rect);
                var paint=new PaintEventArgs(g,rect);
                OnPaintBackground(paint);
                OnPaint(paint);
            }
            CheckShop(frame.GetPixel(pixel.X,pixel.Y).ToArgb()==Ink.ToArgb(),"stale footer cleared, "+scenario);
        }

        void Pick(string vendor){
            int index=traders.Items.IndexOf(vendor);
            CheckShop(index>=0,"missing trader "+vendor);
            traders.SelectedIndex=index;
        }

        static void Press(Control control,Keys key){
            var message=Message.Create(control.Handle,0x100,(IntPtr)key,IntPtr.Zero);
            CheckShop(control.PreProcessMessage(ref message),"unhandled key "+key);
        }

        void CheckGeometry(Loot view,string previews){
            if(previews!=null)Directory.CreateDirectory(previews);
            ranks[2].Focus();
            CheckShop(queryHint.Visible && GetChildAtPoint(queryHint.Location+new Size(4,4))==queryHint,
                "empty and unfocused search shows its prompt above the native edit control");
            foreach(int width in new[]{826,900,1101,1254}){
                view.ClientSize=new Size(width,width==826?572:880);
                foreach(int dpi in new[]{96,120,144}){
                    LayoutContent(dpi);
                    traders.TopIndex=offers.TopIndex=0;
                    var first=traders.GetItemRectangle(0);
                    var itemArea=Columns(new Rectangle(offers.Left,offers.Top,offers.ClientSize.Width,offers.ItemHeight)).Item;
                    if(previews!=null && (dpi==96 || width==1254)){
                        // DrawToBitmap prints siblings in reverse z-order. The empty native edit
                        // is already obscured by the cue, so omit its covered pixels from the print.
                        query.Hide();
                        try{SaveAtlasFrame(view,previews,$"shop-launcher-{width}-{dpi}");}
                        finally{query.Show();}
                    }
                    CheckShop(traders.Top+first.Top==panel.Top && header.Top==panel.Top &&
                        traders.Right<panel.Left && panel.Right<ClientSize.Width &&
                        foot.Bottom<=Height && itemArea.Width>=Px(77),"grid bounds at "+width+" / "+dpi);
                    CheckShop(ranks.All(radio=>reputation.Contains(radio.Bounds)) && ranks[2].Checked &&
                        !search.IntersectsWith(reputation) && search.Contains(query.Bounds) &&
                        !title.IntersectsWith(search) && ranks.All(radio=>radio.TabStop==radio.Checked),
                        $"reputation layout at {width} / {dpi}, title {title}, search {search}, query {query.Bounds}, group {reputation}, "+
                        "choices "+string.Join(", ",ranks.Select(radio=>$"{radio.Bounds} checked={radio.Checked} tab={radio.TabStop}")));
                }
            }
            LayoutContent(DeviceDpi);
        }
    }
}
