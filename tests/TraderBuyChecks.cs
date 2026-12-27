// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;

partial class Loot {
    sealed partial class TraderPanel {
        public static void CheckBuyRecovery(){
            using var p=new TraderPanel();
            var now=DateTimeOffset.UnixEpoch.AddDays(1);
            var history=new BestQuotes();
            TraderRow a=new(0,"A",null,100,false), b=new(3,"B",1,200,false), c=new(6,"C",null,300,false);
            TraderView Frame(int seconds,params TraderRow[] rows)=>
                new(new("Voyant the Rifleman",2,TimeSpan.FromSeconds(seconds),[]),rows,[]);
            void Show(TraderView view,TraderSnapshot saved=null)=>
                p.Prepare(view,0,1,saved??Snapshot(view,now,"Live"),history,null,null,now);
            void Expect(TraderRow expected){
                var q=p.Selection;
                if(!p.buying || (expected==null ? q!=null :
                    q?.Slot!=expected.Position+1 || q.Name!=expected.Name || q.Copper!=expected.Copper))
                    throw new Exception($"Buy expected {expected?.Name??"pending"}, got {q}");
            }
            var first=Frame(60,a,b,c);
            var confirmed=Snapshot(first,now,"Live");
            history.Add(confirmed with {Seen=now.AddHours(-2),Restock=now.AddHours(-1),
                Stock=[new("Stock",4,"B",1,400)]});
            Show(first,confirmed);
            p.HandleClick(200,12);
            p.HandleClick(100,First+Line+3);
            Expect(b);
            var covered=Frame(60,a with {Hovered=true},c);
            Show(covered,confirmed); // The journal retains the last complete visit during hover.
            Expect(null);
            if(Array.Exists(p.stock,q=>q.Slot==4 && q.Copper!=null))throw new Exception("Stale Buy price");
            Show(Frame(60),confirmed);
            Expect(null);
            if(p.stock.Length!=0)throw new Exception("Stale Buy stock");
            Show(Frame(60) with {Bids=null},confirmed);
            Expect(null);
            Show(Frame(60,a,b with {Copper=null},c),confirmed);
            Expect(null);
            Show(Frame(60,a,b with {Copper=225},c),confirmed);
            Expect(null);
            Show(Frame(60,a,b with {Quantity=2},c));
            Expect(null);
            Show(first,confirmed);
            Expect(b);
            Show(covered);
            Expect(null);
            Show(Frame(60,b,c));
            Expect(b);
            Show(first,confirmed);
            p.ApplySearch("B");
            Expect(b);
            Show(covered,confirmed);
            Expect(null);
            Show(first,confirmed);
            Expect(b);
            Show(covered,confirmed);
            p.ApplySearch("C");
            Expect(c);
            Show(first,confirmed);
            Expect(c);
            p.ApplySearch("");
            p.HandleClick(100,40);
            Expect(b);
            if(!p.discounts)throw new Exception("Expected discount filter");
            Show(covered,confirmed);
            Expect(null);
            Show(first,confirmed);
            Expect(b);
            if(!p.discounts||p.visibleRows.Length!=1)throw new Exception("Lost discount filter on hover");
            Show(covered,confirmed);
            if(p.visibleRows.Length!=0)throw new Exception("Unfiltered rows during hover");
            p.HandleClick(100,40);
            Expect(a);
            Show(first,confirmed);
            Expect(a);
            p.HandleClick(100,First+Line+3);
            Expect(b);
            Show(Frame(0,a,b,c));
            Expect(null);
            var other=c with {Position=b.Position};
            Show(Frame(900,a,other));
            Expect(null);
            var moved=b with {Position=8,Copper=250};
            var duplicate=Frame(900,a,other,moved,moved with {Position=10});
            Show(duplicate);
            Expect(null);
            Show(Frame(900,a,other,moved),Snapshot(duplicate,now,"Live"));
            Expect(null);
            var single=Frame(900,a,other,moved);
            var savedSingle=Snapshot(single,now,"Live");
            Show(duplicate,savedSingle); // The second screen offer is not in the journal yet.
            Expect(null);
            Show(Frame(900,a,other,moved,moved with {Position=10,Copper=null}),savedSingle);
            Expect(null);
            Show(single,savedSingle);
            Expect(moved);
            Show(Frame(900,a,other));
            p.HandleClick(100,First+3);
            Show(Frame(900,a,other,moved));
            Expect(a);
            Console.WriteLine("PASS Buy selection, covered prices, search, discounts, restock, ambiguity and manual override");
        }

        public static void CheckBuyBookmark(){
            using var p=new TraderPanel();
            var now=DateTimeOffset.UnixEpoch.AddDays(1);
            TraderRow deal=new(0,"Bronze Key",5,200,false), other=new(3,"Silver Key",5,300,false);
            var view=new TraderView(new("Louis",2,TimeSpan.FromMinutes(5),[]),[deal,other],[]);
            var saved=Snapshot(view,now,"Live");
            var history=new BestQuotes();
            history.Add(saved with {Seen=now.AddHours(-2),Restock=now.AddHours(-1),
                Stock=[saved.Stock[0] with {Copper=400}]});
            void Read()=>p.Prepare(view,0,1,saved,history,null,null,now);
            Read();
            p.HandleClick(200,12);
            p.ApplySearch("Key");
            p.HandleClick(100,40);
            void Check(string step){
                if(!p.buying || p.search!="Key" || !p.discounts || p.visibleRows.Length!=1 || p.SelectedName!=deal.Name)
                    throw new Exception($"{step}: Buy={p.buying}, search={p.search}, discounts={p.discounts}, rows={p.visibleRows.Length}");
            }
            Check("Before gap");
            var restore=p.Bookmark();
            p.OnVisibleChanged(EventArgs.Empty); // Hidden panel, no live windows.
            Read();
            restore(p);
            Check("After bookmark");
            p.HandleClick(100,40);
            if(p.discounts || p.visibleRows.Length!=2)throw new Exception("Cannot clear restored discount filter");
            p.HandleClick(100,40);
            p.OnVisibleChanged(EventArgs.Empty);
            Read();
            if(p.buying || p.discounts || p.buyTab.Search!="")throw new Exception("New visit inherited Buy filters");
            Console.WriteLine("PASS Buy bookmark preserves search and discounts only on resume");
        }
    }

    public static int CheckTraderBuy(){
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var item=new TraderQuote("Stock",1,"Copper",5,750);
        var visit=new TraderSnapshot(now,"Live","Eloise",2,now.AddHours(1),[],[item]);
        var history=new BestQuotes();
        BuyChange? Check(TraderQuote q)=>BuyChange.Compare(history.Rates,visit,q);
        void Require(bool ok,string label){if(!ok)throw new Exception(label);}
        Require(Check(item)==null,"No previous visits");
        history.Add(visit);
        Require(Check(item)==null,"Same restock");
        var past=visit with {Seen=now.AddHours(-2),Restock=now.AddHours(-1),Stock=[item with {Copper=1000}]};
        history.Add(past with {Rank=1});
        history.Add(past with {Vendor="Louis"});
        Require(Check(item)==null,"Different trader or rank");
        history.Add(past with {Seen=now.AddHours(-4),Restock=now.AddHours(-3),Stock=[item with {Copper=2000}]});
        history.Add(past);
        Require(Check(item with {Slot=3}) is {Previous:1000,Difference:250,Percent:25,Label:"SAVE 25%"},"Last match across slots");
        Require(Check(item with {Copper=1120}) is {Difference:-120,Percent:-12,Label:"PAY 12% MORE"},"Higher price");
        Require(Check(item with {Copper=1000}) is {Difference:0,Row:"Same"},"Same price");
        Require(Check(item with {Badge=1})==null&&Check(item with {Name="Other"})==null,"Different badge or name");
        Require(Check(item with {Copper=null})==null&&Check(item with {Copper=0})==null&&Check(item with {Name=null})==null,"Unreadable");
        Require(BuyChange.Compare(history.Rates,visit with {Restock=now},item)==null&&
            BuyChange.Compare(history.Rates,visit with {Restock=null},item)==null,"Reset or missing timer");
        Require(new BuyChange(10000,1).Row=="<0.1% less","Small savings");
        BuyChange? Advice(params TraderSnapshot[] visits){
            var index=new BestQuotes();
            foreach(var snapshot in visits)index.Add(snapshot);
            return BuyChange.Compare(index.Rates,visit,item);
        }
        var repeat=past with {Seen=past.Seen.AddMinutes(1),Restock=past.Restock?.AddSeconds(5)};
        var conflict=repeat with {Stock=[item with {Slot=3,Copper=600}]};
        var batch=new[]{past,conflict,visit};
        var folder=Directory.CreateTempSubdirectory("trader-buy-");
        var file=Path.Combine(folder.FullName,"visits.json");
        try{
            UserData.SaveJson(file,batch);
            var loaded=TraderJournal.Load(folder.FullName,out int skipped);
            Require(skipped==0&&loaded.Length==3&&loaded[0].Seen==visit.Seen,"Reload newest first");
            var live=Advice(batch);
            var reload=Advice(loaded);
            if(live!=null||reload!=null){
                Console.Error.WriteLine($"Conflicting asks gave live '{live?.Label}' and reloaded '{reload?.Label}'");
                return 1;
            }
            string valid=System.Text.Json.JsonSerializer.Serialize(visit);
            string mixed=$"[null,{valid},{{\"Rank\":\"invalid\"}}]";
            File.WriteAllText(file,mixed);
            var recovered=TraderJournal.Load(folder.FullName,out int rejected);
            Require(rejected==2 && recovered.Length==1 && recovered[0].Vendor==visit.Vendor &&
                File.ReadAllText(file)==mixed,"Isolate bad visits without rewriting history");
        }finally{File.Delete(file);folder.Delete();}
        Require(Advice(past,repeat,visit)?.Previous==1000&&Advice(visit,repeat,past)?.Previous==1000,"Identical repeats");
        Require(Advice(past,conflict,past,visit)==null,"Repeat cannot resolve a conflict");
        foreach(int step in new[]{3,4,5}){
            var bridge=repeat with {Restock=past.Restock?.AddSeconds(step)};
            var late=conflict with {Restock=past.Restock?.AddSeconds(2*step)};
            var observations=new[]{past,bridge,late,visit};
            for(int a=0;a<4;a++)for(int b=0;b<4;b++)for(int c=0;c<4;c++){
                if(a==b || b==c || a==c)continue;
                int d=6-a-b-c;
                Require(Advice(observations[a],observations[b],observations[c],observations[d])==null,
                    $"Overlapping timer readings at {step}s in order {a}{b}{c}{d}");
            }
            var liveIndex=new BestQuotes();
            foreach(var snapshot in observations)liveIndex.Add(snapshot);
            Require(BuyChange.Compare(liveIndex.Rates,visit,item)==null,"Live timer chain");
            Require(Advice(past,late,visit)?.Previous==600,"Separated restocks");
        }
        Require(Advice(past,visit,visit with {Stock=[item with {Copper=600}]})==null,"Conflicting current stock");
        // More than two separate groups may still be connected by delayed readings.
        // Verify both sides of the history/live boundary, including the current visit.
        foreach(int step in new[]{3,4,5})
        foreach(bool disagree in new[]{true,false}){
            var chain=new System.Collections.Generic.List<TraderSnapshot>();
            foreach(int offset in new[]{0,2,4,1,3}){
                var sample=offset==0 && disagree?conflict:past;
                chain.Add(sample with {Restock=past.Restock?.AddSeconds(step*offset)});
            }
            chain.Add(visit);
            for(int split=0;split<=chain.Count;split++){
                var index=new BestQuotes();
                // Journal entries arrive most recent first, live entries in arrival order.
                for(int i=split-1;i>=0;i--)index.Add(chain[i]);
                for(int i=split;i<chain.Count;i++)index.Add(chain[i]);
                Require(BuyChange.Compare(index.Rates,visit,item)?.Previous==(disagree?(int?)null:1000),
                    $"Delayed restock chain at {step}s with split {split}, conflict {disagree}");
            }
        }
        var fresh=past with {Seen=now.AddMinutes(-30),Restock=now.AddMinutes(-10),Stock=[item with {Copper=900}]};
        Require(Advice(past,fresh,fresh with {Stock=[item]})==null,"No fallback past a conflicting restock");
        Require(Advice(past,conflict with {Rank=1},conflict with {Stock=[item with {Badge=1}]},visit)?.Previous==1000,
            "Conflicts stay scoped to rank and badge");
        Require(Advice(past,conflict,fresh,visit)?.Previous==900&&Advice(visit,fresh,conflict,past)?.Previous==900,
            "Clean restock restores comparison");
        Init();
        LoadDigits();
        using(var tile=new System.Drawing.Bitmap(106,106)){
            void Draw(int digit,int x,int y){
                foreach(var p in glyphs[digit])tile.SetPixel(74+x+p.X,77+y+p.Y,System.Drawing.Color.White);
            }
            void Clear(){using var g=System.Drawing.Graphics.FromImage(tile);g.Clear(System.Drawing.Color.Black);}
            int? Count()=>TraderQuantity(tile,0,0,false);
            foreach(int unit in new[]{6,8}){
                Clear();
                Draw(unit,13,3);
                Require(Count()==unit,"Single trader digit");
                for(int i=0;i<9;i++)
                    for(int j=6;j<15;j++)
                        if(i%3!=2 && j%3!=2)tile.SetPixel(74+i,77+j,System.Drawing.Color.White);
                Require(Count()==unit,"Grid is not a tens digit");
                foreach(int gap in new[]{3,4}){
                    Clear();
                    Draw(unit,13,3);
                    Draw(1,12-gap-System.Linq.Enumerable.Max(glyphs[1],p=>p.X),6);
                    Require(Count()==10+unit,$"Trader pair with {gap} empty columns, got {Count()}");
                }
            }
        }
        TraderPanel.CheckBuyRecovery();
        TraderPanel.CheckBuyBookmark();
        var louis=new PilotResult("Louis",2,now.AddHours(1).ToUnixTimeSeconds(),115,2,[]);
        var eloise=louis with {Vendor="Eloise",Rank=4,Roll=105};
        foreach(var order in new[]{new[]{louis,eloise},new[]{eloise,louis}}){
            Require(TraderPilot.BestHint("Rapier",order)==$"Est. {TraderPanel.Ask(725)}  ·  Eloise R4","Higher rounded Rapier estimate");
            Require(TraderPilot.BestHint("Lionne",order)==$"Est. {TraderPanel.Ask(8453)}  ·  Louis R2","Higher rounded Lionne estimate");
            Require(TraderPilot.BestHint("unknown",order)==null,"Unknown hint");
        }
        Console.WriteLine("PASS trader purchase comparison, restock, rank, badge, amount and percentage");
        return 0;
    }
}
