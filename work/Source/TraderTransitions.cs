// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot {
    // At 720p the hourglass is clipped on the right. Its left margin stays dark
    // and both ends are still visible. Reject bright scenery before a large copy.
    static bool TraderProbeShape(Bitmap tile,int offset=0){
        int left=0,top=0,bottom=0;
        for(int y=0;y<28;y+=2){
            for(int x=0;x<10;x+=2)if(G(tile,offset+x,y)>140)left++;
            for(int x=18;x<32;x+=2)if(G(tile,offset+x,y)>140){
                if(y<14)top++;
                if(y>=16)bottom++;
            }
        }
        return left<=4 && top>=6 && bottom>=8;
    }

    const int TraderGapMs=380,TraderTimerGapMs=550;
    IntPtr traderWindow;
    bool missedTraderFrame;
    sealed record TraderBookmark(string Vendor,int Rank,DateTimeOffset End,long Deadline,Action<TraderPanel> Restore);
    TraderBookmark traderBookmark,traderBuyBookmark;

    static bool SameTraderCycle(string vendor,int rank,DateTimeOffset end,TraderShop shop,DateTimeOffset now)=>
        shop!=null && vendor==shop.Vendor && rank==shop.Rank && end>now &&
        shop.Remaining is TimeSpan left && left>TimeSpan.Zero &&
        Math.Abs((now+left-end).TotalSeconds)<=5;

    TraderShop CurrentTraderHeader(int origin,bool probeMissing){
        // A missed probe may still leave an intact name, rank, caption and timer.
        // Re-read just the header, never reuse the previous bitmap as evidence.
        if(probeMissing){
            if(GetForegroundWindow()!=gameWindow)return null;
            using var g=Graphics.FromImage(traderFrame);
            CaptureRegion(g,0,0,1024,320,true,origin:new Point(origin,0));
        }
        var previous=cachedFrame;
        var pixels=scanPixels;
        try{
            cachedFrame=traderFrame;
            scanPixels=traderPixels;
            return ReadTraderShop(traderFrame,0);
        }finally{
            cachedFrame=previous;
            scanPixels=pixels;
        }
    }

    // Native 720p and 1050p can lose just the timer. Keep the confirmed list
    // for at most one inventory interval, with current evidence for every offer.
    static bool SameTraderStock(TraderSnapshot saved,TraderView live){
        if(live.Shop.Vendor!=saved.Vendor || live.Shop.Rank!=saved.Rank ||
            live.Rows.Length==0 || live.Rows.Length!=saved.Stock.Length)return false;
        for(int i=0;i<live.Rows.Length;i++){
            var row=live.Rows[i];
            var quote=saved.Stock[i];
            if(row.Position+1!=quote.Slot || row.Copper==null || row.Copper!=quote.Copper ||
                row.Quantity!=quote.Badge || row.Name!=null && row.Name!=quote.Name)return false;
        }
        return true;
    }

    // An icon alone does not identify a shop. Never bridge two unconfirmed scans,
    // a different header, a reset or an expired price. No feedback or upload here.
    bool BridgeTrader(int origin,bool probeMissing=false,TraderView live=null){
        if(traderPanel?.Visible!=true || origin!=lastTraderOrigin ||
            Environment.TickCount64-lastTraderRead>(live==null?TraderGapMs:TraderTimerGapMs) ||
            traderJournal?.Saved is not {Restock:DateTimeOffset end} saved)return false;
        if(live==null){
            var header=CurrentTraderHeader(origin,probeMissing);
            missedTraderFrame=header==null;
            if(!SameTraderCycle(saved.Vendor,saved.Rank,end,header,DateTimeOffset.Now))return false;
        }else if(live.ScrollY!=traderPanel.CurrentScroll || !SameTraderStock(saved,live))return false;
        if(GetForegroundWindow()!=gameWindow || end<=DateTimeOffset.Now)return false;
        traderVisited=true;
        sample.Path="trader";
        return true;
    }

    // Hide immediately on a dark frame. Keep navigation only, for one missed
    // hub scan. The next visit still needs fresh pixels and two observations.
    void EndTraderFrame(bool allowResume){
        traderBookmark=null;
        // A Buy click moves the panel and may interrupt capture. Keep just the tab
        // through a short gap, never any quotes, selection or journal evidence.
        if(!allowResume || traderWindow!=gameWindow || traderBuyBookmark!=null &&
            (Environment.TickCount64>traderBuyBookmark.Deadline || GetForegroundWindow()!=traderWindow))
            traderBuyBookmark=null;
        else if(traderPanel?.Visible==true && GetForegroundWindow()==traderWindow)
            traderBuyBookmark=traderPanel.RememberBuy(lastTraderRead);
        traderPanel?.TrackBuyRecovery(traderBuyBookmark);
        if(allowResume && missedTraderFrame && traderPanel?.Visible==true &&
            traderJournal?.Display is {Restock:DateTimeOffset end} saved &&
            Environment.TickCount64-lastTraderRead<=TraderGapMs &&
            end>DateTimeOffset.Now && GetForegroundWindow()==traderWindow)
            traderBookmark=new(saved.Vendor,saved.Rank,end,lastTraderRead+TraderGapMs,traderPanel.Bookmark());
        missedTraderFrame=false;
    }

    sealed partial class TraderPanel {
        // A timerless first frame consumes the normal resume key. Keep the hidden
        // panel hidden until the original Buy deadline or a complete header.
        (TraderBookmark Key,bool Waiting) buyRecovery;
        public void TrackBuyRecovery(TraderBookmark key)=>buyRecovery=(key,false);
        bool WaitForBuyTimer(TraderShop shop,int origin,float zoom,DateTimeOffset now,long tick,
            ref Action<TraderPanel> restore){
            var (key,waiting)=buyRecovery;
            if(key==null)return false;
            buyRecovery=default;
            if(restore!=null || view!=null || origin!=anchor || zoom!=factor || tick>key.Deadline ||
                key.End<=now || shop.Vendor!=key.Vendor || shop.Rank!=key.Rank)return false;
            if(shop.Remaining==null){
                buyRecovery=(key,true);
                return true;
            }
            if(waiting && SameTraderCycle(key.Vendor,key.Rank,key.End,shop,now))restore=key.Restore;
            return false;
        }
        public TraderBookmark RememberBuy(long lastRead){
            // A click can precede the second inventory scan. Use the displayed
            // header only as a navigation key, even before a journal entry exists.
            if(!buying || view?.Shop.Remaining is not TimeSpan left || left<=TimeSpan.Zero)return null;
            var until=DateTimeOffset.FromUnixTimeSeconds(checkedAt)+left;
            if(until<=DateTimeOffset.Now)return null;
            return new(view.Shop.Vendor,view.Shop.Rank,until,lastRead+1200,RestoreBuy);
        }
        static void RestoreBuy(TraderPanel panel){
            panel.buying=true;
            panel.RefreshRows();
        }
        public Action<TraderPanel> Bookmark(){
            var tabs=(sellTab,buyTab,buying,discounts);
            return panel=>{
                (panel.sellTab,panel.buyTab,panel.buying,panel.discounts)=tabs;
                panel.RefreshRows();
            };
        }
        public void PresentReading(TraderView next,int origin,float zoom,TraderSnapshot saved,BestQuotes index,
            Bitmap capture,PilotResult[] prices,Dictionary<string,List<Bid>> market,Action<TraderPanel> restore){
            if(WaitForBuyTimer(next.Shop,origin,zoom,DateTimeOffset.Now,Environment.TickCount64,ref restore))return;
            if(restore==null){Present(next,origin,zoom,saved,index,capture,prices,market);return;}
            if(!Prepare(next,origin,zoom,saved,index,capture,prices,DateTimeOffset.Now,market))return;
            restore(this);
            LayoutPanel();
        }
    }
}
