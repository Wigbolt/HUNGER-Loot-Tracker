// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

partial class Loot {
    public static void CheckTraderFeedbackHover(){
        if(products.Count==0)Init();
        var folder=Directory.CreateTempSubdirectory("trader-feedback-");
        try{
            using var app=new PreviewLauncher();
            app.traderProfile="Main";
            var clock=new SyncClock();
            var now=clock.GetUtcNow();
            using var wire=new PilotFixture{Offline=true};
            UserData.Write(Path.Combine(folder.FullName,"participation.txt"),"1");
            var quote=new PilotResult("Eloise",1,now.AddHours(1).ToUnixTimeSeconds(),110,2,[]);
            UserData.SaveJson(Path.Combine(folder.FullName,"quotes.json"),new {Received=now,Rows=new[]{quote}});
            using var pilot=app.pilot=new TraderPilot(folder.FullName,new HttpClient(wire,false),clock);
            pilot.History=Task.FromResult(new BestQuotes());
            pilot.History.Result.Add(new(now,"Live","Eloise",1,now.AddHours(1),[],[]));
            if(pilot.Hint("Gold Key")==null)throw new Exception("Missing fixture hint");
            // A valid community quote must not open another bar above an inline price.
            var slot=new Entry{slot=-1,item=System.Linq.Enumerable.First(products,p=>p.name=="Gold Key"),
                count=1,bounds=new Rectangle(451,533,106,106)};
            app.hover.WaitForBid=null;
            app.hover.HasInlinePrice=_=>true;
            app.hover.Follow(slot,null,true,new Point(500,580));
            if(!app.hover.Active || app.hover.Visible)throw new Exception("Unexpected inline hover window");
            app.hover.Clear();
            var cursor=new Point(1312,733);
            var ask=new TraderRow(0,"Bronze Key",5,460,true);
            int errors=0;
            foreach(int? copper in new int?[]{2560,null}){
                var index=new BestQuotes();
                app.historicalQuotes=Task.FromResult(index);
                app.traderJournal=new TraderJournal(folder.FullName);
                var view=new TraderView(new("Louis",1,TimeSpan.FromMinutes(10),[]),[ask],
                    [new("Items",1,"Gold Key",1,copper)]);
                var visit=Snapshot(view,now,"Live");
                app.traderJournal.Observe(visit);
                app.traderJournal.Observe(visit);
                var hover=view with {Bids=null};
                var expected=app.TraderFeedback(hover,new Point(100,390));
                if(!expected.Contains("Lowest ask seen"))throw new Exception("Missing fixture ask");
                try{
                    var actual=app.TraderFeedback(hover,cursor);
                    if(actual!=expected){Console.WriteLine($"FAIL shop hover replaced by {actual}");errors++;}
                }catch(InvalidOperationException e){Console.WriteLine($"FAIL shop hover: {e.Message}");errors++;}
                var covered=hover with {Rows=[ask with {Copper=null}]};
                if(app.TraderFeedback(covered,cursor)!=app.TraderFeedback(covered,Point.Empty))
                    throw new Exception("Covered ask fell through to bag");
                var bag=app.TraderFeedback(hover with {Rows=[ask with {Hovered=false}]},cursor);
                if(bag.Contains("Community")!=copper.HasValue)throw new Exception("Unexpected bag hint");
                app.pilot=null;
                var local=app.TraderFeedback(hover with {Rows=[ask with {Hovered=false}]},cursor);
                app.pilot=pilot;
                if(local.Contains("Highest bid seen")!=copper.HasValue)throw new Exception("Unexpected local comparison");
            }
            if(errors!=0||wire.Reads+wire.Attempts!=0)throw new Exception($"Trader feedback failures: {errors}");
            Console.WriteLine("PASS shop hover precedes both readable and missing bids, bag-only hints preserved");
        }finally{folder.Delete(true);}
    }
}
