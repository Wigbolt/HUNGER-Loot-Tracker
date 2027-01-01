// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    static void CheckTraderStashRates(){
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var index=new TraderRates();
        TraderSnapshot Visit(string vendor,int roll){
            var slots=new[]{"Gold Key","Silver Key","Heavy Ammunition","Heavy Ammunition"}
                .Select((name,i)=>new TraderQuote("Stash",i+1,name,i==3?7:1,TraderPrediction(name,3,roll))).ToArray();
            var page=GroupStash(new(slots,new(),""));
            if(page.Slots.Length!=4 || page.Items.Length!=3 || page.Items[2].Badge!=8)
                throw new Exception("Stash stack grouping");
            return new(now,"Live",vendor,3,now.AddMinutes(2),page.Items,[]);
        }
        var a=Visit("Reynauld",103);
        var b=Visit("Eloise",109);
        index.Compare(a,now,stash:true);
        var bag=a with {Inventory=[a.Inventory[2] with {Section="Items"}]};
        index.Add(bag);
        var order=index.Compare(b,now,stash:true);
        if(order.Length!=2 || order[0].Vendor!="Eloise" || order[1].Vendor!="Reynauld" ||
           order[0].Bid(b.Inventory[2])!=240 || order[1].Bid(a.Inventory[2])!=227)
            throw new Exception("Stash unit prices");
        if(index.Compare(b,now).Length!=0 || index.Compare(b,now.AddSeconds(115),stash:true).Length!=0 ||
           index.Compare(b with {Restock=null},now,stash:true).Length!=0 ||
           index.Compare(b with {Inventory=[b.Inventory[0]]},now,stash:true).Length!=0)
            throw new Exception("Stash rate leaked, expired or unconfirmed");
        index.Add(bag with {Inventory=[bag.Inventory[0] with {Copper=240}]});
        if(index.Compare(b,now,stash:true).Length!=1)throw new Exception("Contradictory bag did not veto stash evidence");
        var board=new BestQuotes();
        foreach(var visit in new[]{a,b})
            board.Add(visit with {Inventory=visit.Inventory.Select(q=>q with {Section="Items"}).ToArray()});
        var missing=b.Inventory[0] with {Copper=null};
        var partialPage=b with {Inventory=[missing,b.Inventory[1]]};
        bool retained=board.Rates.Compare(partialPage,now,stash:true).Length==2;
        var conflict=partialPage with {Inventory=[missing,b.Inventory[1] with {Copper=b.Inventory[1].Copper+1}]};
        if(board.Rates.Compare(conflict,now,stash:true).Length!=0)
            throw new Exception("Stash conflict ignored alongside missing price");

        // Keep three anchors so the panel regression is independent of the fallback above.
        var unread=new TraderQuote("Stash",4,"Bronze Key",1,null);
        var page=b with {Inventory=[unread,..b.Inventory]};
        var view=new TraderView(new(b.Vendor,b.Rank,TimeSpan.FromMinutes(2),[]),[],[],
            ScrollY:null,Stash:new(page.Inventory,new(),""));
        var bid=new Bid("Silver Key",2500,1,now.AddMinutes(2),now);
        using var panel=new TraderPanel();
        using var before=new Bitmap(650,500);
        using var after=new Bitmap(650,500);
        void Draw(Bitmap image,bool market){
            panel.Prepare(view,0,1,page,board,null,null,now,market?new(){{bid.Name,[bid]}}:null);
            if(panel.SelectedName!=unread.Name||panel.PlayerCount!=(market?1:0)||panel.SelectedOffer!=null)
                throw new Exception("Unexpected stash selection or player bid");
            using var g=Graphics.FromImage(image);
            g.ScaleTransform(1/TraderPanel.Unit,1/TraderPanel.Unit);
            panel.PaintVizier(g);
        }
        Draw(before,false);
        Draw(after,true);
        // Only compare the leading text, before the player filter and possible ellipsis.
        bool stable=true;
        for(int y=30;y<56;y++)
            for(int x=12;x<140;x++)stable&=before.GetPixel(x,y)==after.GetPixel(x,y);
        if(!stable||!retained)throw new Exception($"Stash warning stable={stable}, confirmed rates retained={retained}");
    }

    static void CheckTraderStashClips(){
        var root=Environment.GetEnvironmentVariable("HUNGER_TRADER_STASH");
        if(string.IsNullOrEmpty(root))return;
        // Optional private fixture set. Numbered native frames sampled at 2 fps.
        var saved=(scale,viewLeft);
        var rates=new TraderRates();
        try{
            int n=0;
            foreach(var size in new[]{new Size(2560,1440),new Size(2304,1440),new Size(2560,720),new Size(5120,2160)}){
                scale=DisplayScale(size);
                viewLeft=ViewLeft(size,scale);
                using var screen=new WideFrame(size,CaptureMode.Hub);
                screen.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
                using var app=new Loot{preparedDisplay=size,wideFrame=screen};
                int count=0,max=0,priced=0,bag=0;
                bool compared=false;
                var start=DateTimeOffset.Now;
                foreach(var file in Directory.GetFiles(Path.Combine(root,n==3?"native3":n.ToString()),"*.png").Order()){
                    using var original=new Bitmap(file);
                    if(original.Size!=size)throw new Exception("Stash fixture size");
                    using(var g=Graphics.FromImage(screen.Image))g.DrawImageUnscaled(original,0,0);
                    // Advance the stored deadline by the recorded time, independent of CPU speed.
                    var instant=DateTimeOffset.Now;
                    app.stashRestock+=instant-start-TimeSpan.FromMilliseconds(500);
                    start=instant;
                    int origin=app.TraderAt(0)?0:viewLeft>0 && app.TraderAt(viewLeft)?viewLeft:-1;
                    var view=origin<0?null:app.CaptureAlignedTrader(ref origin,true,Point.Empty);
                    if(view==null){app.LeaveTraderStash();continue;}
                    if(view.Stash is not StashList list){
                        if(app.InTraderStash || view.Bids.Any(q=>q.Section=="Stash"))throw new Exception("Stale stash on tab change");
                        if(view.Bids.Length>0)bag++;
                        continue;
                    }
                    count++;
                    max=Math.Max(max,list.Slots.Length);
                    if(view.Bids.Length!=0 || view.ScrollY!=null || list.Slots.Any(s=>s.Section!="Stash") ||
                       list.Slots.Select(s=>s.Slot).Distinct().Count()!=list.Slots.Length)throw new Exception("Stash leaked into bag or duplicated slots");
                    var snap=StashSnapshot(view,instant);
                    if(snap.Vendor!=(n==0?"Reynauld":n==3?"Jean Fondeur":"Eloise") || snap.Rank!=(n==3?2:3))
                        throw new Exception($"Stash vendor {snap.Vendor} rank {snap.Rank} on {file}");
                    var current=rates.Compare(snap,instant,stash:true);
                    if(current.Length>0){
                        priced++;
                        if(current.Single(r=>r.Vendor==snap.Vendor).Roll!=(n==0?103:n==3?89:109))throw new Exception("Incorrect rate");
                    }
                    var ammo=list.Items.FirstOrDefault(q=>q.Name=="Heavy Ammunition");
                    if(ammo?.Badge>307)throw new Exception("Double counted ammunition");
                    if(n<2 && ammo?.Badge==307 && ammo.Copper==(n==0?227:240) &&
                       (n==0 || current.Length==2 && current[0].Bid(ammo)==240 && current[1].Bid(ammo)==227))compared=true;
                    if(n==2 && ammo?.Copper==240 && current.Length==2)compared=true;
                    if(n==3 && snap.Stock.Select(q=>q.Copper).SequenceEqual(new int?[]{213356,3943,1002,1363,1335,209}))compared=true;
                }
                Console.WriteLine($"COVER {n} frames={count} max={max} priced={priced} inventory={bag} compared={compared}");
                if(!compared || count<new[]{47,50,57,40}[n] || max<new[]{230,240,220,130}[n] || priced<20 || bag<1)
                    throw new Exception("Trader Stash replay "+size);
                app.wideFrame=null;
                n++;
            }
        }finally{(scale,viewLeft)=saved;}
    }
}
