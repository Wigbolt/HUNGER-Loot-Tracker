// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using static MarketRules;

partial class Loot {
    sealed class OrderReply(string json):HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel)=>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)});
    }
    sealed partial class TradePanel {
        public Bid CacheChoice=>chosen;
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
        return failed==0?0:1;
    }
}
