// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static MarketRules;

partial class Loot {
    sealed class OrderReply(string json):HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel)=>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)});
    }
    sealed partial class TradePanel {
        public Bid CacheChoice=>chosen;
        public int CacheTick=>clock.Interval;
        public Bid CacheTop=>levels.FirstOrDefault();
        public void CacheReload(DateTimeOffset now)=>Reload(now);
        public void CachePaint(Graphics canvas){
            using var paint=new PaintEventArgs(canvas,ClientRectangle);
            OnPaint(paint);
        }
        public void CacheClick(int row)=>OnMouseClick(new MouseEventArgs(MouseButtons.Left,1,
            Split+Gutter+10,LevelY+row*LevelH+5,0));
    }
    static void CheckOrderReload(Action<string,bool> check){
        const string input="Fresh Gunpowder",output="Heavy Ammunition";
        var start=DateTimeOffset.UnixEpoch.AddDays(20000);
        var bid=new Bid(output,700,1,start.AddMinutes(5),start,ItemId:"round");
        var ask=bid with {Name=input,Side="sell",ItemId="powder",Price=40,Quantity=5};
        var end=start.AddSeconds(1);
        using var owner=new PreviewLauncher{storage=new(){Capacity=80},marketSnapshot=new()};
        using var post=new TradePanel(owner,output,true){Size=new Size(1100,760)};
        using var image=new Bitmap(post.Width,post.Height);
        using var canvas=Graphics.FromImage(image);
        using var craft=new CraftAssistant(owner,()=>{});
        craft.Toggle();
        void Reload(DateTimeOffset now){
            post.CacheReload(now);
            craft.Sync(now);
        }
        owner.marketSnapshot=new(){[output]=[bid,bid with {Price=900,Expires=end}],
            [input]=[ask,ask with {Price=50,Quantity=1,Expires=end}]};
        Reload(start);
        post.CachePaint(canvas);
        post.CacheClick(1);
        check("F7 live row and full craft depth",post.CacheChoice==bid &&
            craft.Quote(output,1) is {Buy:250,Output:900,Advantage:650});

        // A queued click can arrive after Reload invalidates the view but before its next paint.
        Reload(end);
        post.CacheClick(0);
        check($"F7 after expiry chose {post.CacheChoice?.Price}",post.CacheChoice==bid);
        check("five of six ingredients give no profit estimate",craft.Quote(output,1) is
            {Buy:null,Output:700,Advantage:null,Parts:[{Listed:5,Short:6}]});
        post.CachePaint(canvas);
        owner.marketSnapshot=new(){[output]=[bid with {Price=650},bid with {Price=600}],
            [input]=[ask with {Price=45,Quantity=6}]};
        Reload(end);
        post.CacheClick(0);
        check($"F7 replacement chose {post.CacheChoice?.Price}",post.CacheChoice?.Price==650);
        check("replacement restores full craft depth",craft.Quote(output,1) is {Buy:270,Output:650,Advantage:380});
        post.CachePaint(canvas);
        post.CacheClick(1);
        check("repainted row accepts clicks",post.CacheChoice?.Price==600);
        owner.marketSnapshot.Clear();
        Reload(end);
        post.CacheClick(0);
        check("cleared feed stays empty",post.CacheChoice==null && craft.Quote(output,1).Buy==null);
        post.CachePaint(canvas);
    }
    static void CheckOrderClock(Action<string,bool> check){
        const string item="Heavy Ammunition";
        var start=DateTimeOffset.UnixEpoch.AddDays(20000);
        var current=new Bid(item,700,1,start.AddHours(1),start,ItemId:"round");
        var future=current with {Price=900,Captured=start.AddSeconds(1),Expires=start.AddSeconds(2)};
        using var owner=new PreviewLauncher{storage=new(){Capacity=80}};
        foreach(bool mixed in new[]{true,false}){
            owner.marketSnapshot=new();
            using var post=new TradePanel(owner,item,true);
            int updates=0;
            using var craft=new CraftAssistant(owner,()=>updates++);
            craft.Toggle();
            var rows=mixed?new[]{current,future}:new[]{future};
            using var http=new HttpClient(new OrderReply(JsonSerializer.Serialize(rows)));
            owner.marketSnapshot=MarketClient.Download(http,default).GetAwaiter().GetResult();
            craft.Sync(start);
            post.CacheReload(start);
            var before=craft.Quote(item,1);
            var first=mixed?current:null;
            string label=mixed?"mixed":"future only";
            craft.Sync(future.Captured.AddTicks(-1));
            check($"{label} before capture",updates==1 && craft.Quote(item,1)==before &&
                before.Output==(mixed?current.Price:ValueOf(item)) && post.CacheTop==first);
            check($"{label} F7 next tick {post.CacheTick} ms",post.CacheTick==1000);
            post.CacheReload(future.Captured.AddTicks(-1));
            check($"{label} F7 just before capture",post.CacheTop==first && post.CacheTick==1);
            craft.Sync(future.Captured);
            post.CacheReload(future.Captured);
            var price=craft.Quote(item,1).Output;
            check($"{label} Crafting at capture {price}",price==900 && updates==2);
            check($"{label} F7 at capture {post.CacheTop?.Price}",post.CacheTop==future &&
                post.CacheChoice==(first??future) && post.CacheTick==1000);
            craft.Sync(future.Expires);
            post.CacheReload(future.Expires);
            check($"{label} expiry",craft.Quote(item,1).Output==before.Output && updates==3 &&
                post.CacheTop==first && post.CacheTick==15000);
            craft.Sync(start.AddMinutes(15));
            post.CacheReload(start.AddMinutes(15));
            check($"{label} age limit",craft.Quote(item,1).Output==ValueOf(item) && post.CacheTop==null);
        }
        var next=DateTimeOffset.MaxValue;
        check("no wake for invalid or empty interval",
            !TrackFresh(future with {Count=0},start,ref next) &&
            !TrackFresh(future with {Expires=future.Captured},start,ref next) && next==DateTimeOffset.MaxValue);
        check("fresh window near date limit",TrackFresh(current with {Captured=next.AddMinutes(-1),Expires=next},
            next.AddSeconds(-1),ref next) && next==DateTimeOffset.MaxValue);
    }
    sealed partial class ActionHost {
        public void CheckRelease(Action<string,bool> check){
            int releases=0;
            var button=new ActionButtonView{MouseUp=(_,e)=>{if(e.Button==MouseButtons.Left)releases++;}};
            Attach(button);
            pressed=button;
            OnMouseUp(new(MouseButtons.Right,1,0,0,0));
            check("right release preserves left press",pressed==button && releases==0);
            OnMouseUp(new(MouseButtons.Left,1,0,0,0));
            check("left release reaches original target",pressed==null && releases==1);
        }
    }
    sealed partial class TradePanel {
        public void CheckStockClicks(Graphics canvas,Action<string,bool> check){
            int visits=0;
            navigate=_=>visits++;
            Action Link(){
                CachePaint(canvas);
                return hits.First(h=>h.rect.Top>=StockStart && h.rect.Left>SX(50) && h.rect.Left<TableRight).click;
            }
            Link()();
            check("current stash link",visits==1);
            var queued=Link();
            stockFilter=3;
            RefreshStorage();
            queued();
            check("filter drops queued link",visits==1 && hits.Count==0);
            stockFilter=2;
            RefreshStorage();
            queued=Link();
            SelectStorage(true);
            queued();
            check("tab drops queued link",visits==1 && hits.Count==0);
            SelectStorage(false);
            queued=Link();
            var detached=owner.marketSnapshot;
            owner.marketSnapshot=new();
            queued();
            check("withdrawn live order blocked before refresh",visits==1);
            owner.marketSnapshot=detached;
            Reload();
            queued=Link();
            owner.marketSnapshot.Clear();
            Reload();
            queued();
            check("stash refresh retires all actions",visits==1 && hits.Count==0);
        }
    }
    static void CheckMarketInput(Action<string,bool> check){
        const string item="Heavy Ammunition";
        var now=DateTimeOffset.UtcNow;
        var order=new Bid(item.ToLowerInvariant(),777,3,now.AddMinutes(5),now,ItemId:"round");
        string row=JsonSerializer.Serialize(order);
        using var owner=new PreviewLauncher{storage=new(){Capacity=80},weaponStorage=new(){Capacity=30}};
        void Publish(string rows){
            using var http=new HttpClient(new OrderReply("["+rows+"]"));
            owner.marketSnapshot=MarketClient.Download(http,default,marketNames.Value).GetAwaiter().GetResult();
        }
        const string side="\"Side\":\"buy\"";
        Publish(row.Replace(side,"\"Side\":\"sell\""));
        var product=products.First(p=>p.name==item);
        var previous=owner.marketSnapshot;
        foreach(string invalid in new[]{row.Replace(side+",",""),row.Replace(side,"\"side\":\"sell\""),
            row.Replace(side,"\"Side\":\"other\""),row.Replace(side,side+",\"side\":\"sell\""),
            row.Replace(side,side+",\"Side\":\"sell\""),row+","+JsonSerializer.Serialize(order with {Name=item,ItemId="other"})}){
            try{Publish(invalid);throw new Exception("Invalid market snapshot accepted");}
            catch(JsonException){}
        }
        check("malformed direction and ID conflicts preserve sell snapshot",previous==owner.marketSnapshot &&
            previous[item].Single().Side=="sell" && owner.HoverBid(product).best==null);
        Publish(row);
        using var post=new TradePanel(owner,item,true);
        using var assistant=new CraftAssistant(owner,()=>{});
        assistant.Toggle();
        check("canonical hover, F7 and craft",owner.HoverBid(product).best?.Price==777 &&
            post.CacheChoice is {Name:item,ItemId:"round"} && assistant.Quote(item,1).Output==777);
        owner.RecordStorage(new(){Capacity=80,Used=1,Seen=DateTime.Now,Slots={[1]=new(item,2,200)}});
        owner.hubPerf.Drain();
        check("canonical stash history",Storage.Load().History.Last().Premium==1154);
        using var stash=new TradePanel(owner,null,true,true){Size=new Size(1200,760)};
        using var image=new Bitmap(stash.Width,stash.Height);
        using var canvas=Graphics.FromImage(image);
        stash.CheckStockClicks(canvas,check);
        using var host=new ActionHost();
        host.CheckRelease(check);
    }
    public static int CheckCachedOrders(){
        string file=Path.Combine(AppContext.BaseDirectory,"buddy-bids.local.json");
        FixtureInput.GuardBenchmark();
        if(positionFile!=Path.Combine(AppContext.BaseDirectory,"orders","position.txt") || File.Exists(file) || File.Exists(Storage.FileName))
            throw new InvalidOperationException("Expected a fresh RaidChecks output folder.");
        Init();
        int failed=0;
        void Check(string name,bool ok){
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} {name}");
        }
        var now=DateTimeOffset.UtcNow;
        var good=new Bid("Bronze Key",700,2,now.AddHours(1),now,1,"key");
        var bad=good with {Count=0,Price=900};
        var open=good with {Name="Open",Price=0,Negotiable=true};
        var old=new {Name="Legacy",Price=400,Quantity=1,good.Expires,good.Captured};
        File.WriteAllText(file,JsonSerializer.Serialize(new object[]{bad,good,open,old,bad with {Count=-1},
            good with {Quantity=0},good with {Price=-1},good with {Side="other"},null}));
        var cache=ReadBids();
        File.Delete(file); // Only the test fixture in this fresh harness directory.
        Check("cache keeps valid sibling",cache[good.Name].SequenceEqual(new[]{good}));
        Check("legacy defaults",cache["Legacy"].Single() is {ItemId:null,Count:1,Side:"buy"});
        Check("open order survives cache",cache.TryGetValue(open.Name,out var listing) && listing.Single()==open);
        using var owner=new PreviewLauncher{marketSnapshot=cache};
        using var post=new TradePanel(owner,good.Name,true);
        Check($"F7 cache {post.CacheChoice?.Price}",post.CacheChoice==good);
        owner.marketSnapshot=new(){[good.Name]=[bad,good],[open.Name]=[open]};
        post.Reload();
        Check("F7 direct",post.CacheChoice==good && !Fresh(bad,now));
        var visit=new TraderSnapshot(now,"Live","Louis",1,now.AddHours(1),[
            new("Items",1,good.Name,5,460),new("Items",2,"Silver Key",1,1260),new("Items",3,"Gold Key",1,2560)],[]);
        var board=new BestQuotes();
        board.Add(visit);
        board.Add(visit with {Vendor="Eloise"});
        using var trader=new TraderPanel();
        trader.Prepare(new TraderView(new("Louis",1,TimeSpan.FromHours(1),[]),[]),0,1,visit,board,null,null,now,owner.marketSnapshot);
        Check($"trader direct {trader.SelectedOffer?.Price}",trader.SelectedOffer==good && trader.PlayerCount==1);
        using var offers=new TradePanel(owner,open.Name,true);
        Check("open has no fixed quote",offers.CacheChoice==open && QuoteOrders([open],"buy")==default &&
            BestBid([open],0,now)==default);
        Check("depth and hover",QuoteOrders([bad,good],"buy",3)==(2,1400) && BestBid([bad,good],460,now)==(good,1));
        var store=new Storage{Capacity=80,Used=1,Seen=DateTime.Now,Slots={[1]=new(good.Name,2,460)}};
        var holding=Holdings(store,new[]{bad,good}.ToLookup(b=>b.Name)).Single();
        Check("stash and demand",holding.Best==good && holding.Demand==2 && holding.Profit==(2,480));
        owner.RecordStorage(store);
        owner.hubPerf.Drain();
        Check("saved stash premium",!owner.hubPerf.Failed && Storage.Load().History.Last().Premium==480);
        var empty=Holdings(store,new[]{bad}.ToLookup(b=>b.Name)).Single();
        Check("no valid demand",empty.Best==null && empty.Units==2 && empty.Demand==0 && empty.Profit==default);
        const string input="Fresh Gunpowder",output="Heavy Ammunition";
        var ask=good with {Name=input,Side="sell",Price=40,Quantity=6};
        owner.marketSnapshot=new(){[input]=[ask with {Count=0,Price=1},ask],
            [output]=[bad with {Name=output},good with {Name=output}]};
        owner.storage=new(){Capacity=80};
        using var assistant=new CraftAssistant(owner,()=>{});
        assistant.Toggle();
        var quote=assistant.Quote(output,1);
        Check($"craft buy={quote.Buy} sale={quote.Output}",quote.Buy==240 && quote.Output==700);
        using var client=new HttpClient(new OrderReply(JsonSerializer.Serialize(new[]{good,bad})));
        bool rejected=false;
        try{MarketClient.Download(client,default).GetAwaiter().GetResult();}
        catch(JsonException){rejected=true;}
        Check("decoder rejects entire invalid snapshot",rejected);
        using var valid=new HttpClient(new OrderReply(JsonSerializer.Serialize(new[]{open})));
        Check("decoder accepts open listing",MarketClient.Download(valid,default).GetAwaiter().GetResult()[open.Name].Single()==open);
        CheckOrderClock(Check);
        CheckOrderReload(Check);
        CheckMarketInput(Check);
        return failed==0?0:1;
    }
}
