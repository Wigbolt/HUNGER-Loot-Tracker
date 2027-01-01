// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

partial class Loot
{
    // One purse, one tool and a consumable stack. Moves preserve ownership.
    // The oracle uses actions only, independently of slot reconciliation.
    static int CheckMixedStress(int firstSeed,int raids)
    {
        const string purse="Grubber's Purse",tool="Machinist Tongs",plate="Ceramic Armour Plate";
        int bagPrice=TestItem(purse,1,1).item.price,toolPrice=TestItem(tool,1,1).item.price;
        int platePrice=TestItem(plate,1,1).item.price;
        const int steps=50;
        for(int i=0;i<raids;i++) using(var app=new Loot()) {
            int seed=firstSeed+i;
            var rng=new Random(seed);
            int balance=rng.Next(9900,10001),initial=balance,starting=rng.Next(3),units=starting;
            var initialBag=starting==0?new Entry[0]:new[]{TestItem(plate,1,starting)};
            app.CheckReading("start",true,balance,0,initialBag);
            int bag=0,tongs=0; // 0 absent, 1 backpack, 2 equipped, 3 lockbox
            var trace=new List<string>();
            for(int step=0;step<steps;step++) {
                int action=rng.Next(7);
                bool full=rng.Next(2)==0;
                switch(action) {
                    case 0:
                        int next=rng.Next(4);
                        // Expose the box on a deposit or drop to distinguish a transfer.
                        full|=next==3 || next==0;
                        bag=next;
                        break;
                    case 1: tongs=rng.Next(3); full|=tongs==0; break;
                    case 2: units=Math.Min(3,units+1); break;
                    case 3: units=Math.Max(0,units-1); full=true; break;
                    case 4: balance+=rng.Next(1,151); break;
                    case 5: full=true; break;
                    case 6: full=false; break;
                }
                var slots=new List<Entry>();
                var gear=new List<Entry>();
                if(bag==1) slots.Add(TestItem(purse,1,1));
                if(bag==2) gear.Add(TestItem(purse,7,1));
                if(tongs==1) slots.Add(TestItem(tool,slots.Count+1,1));
                if(tongs==2) gear.Add(TestItem(tool,3,1));
                if(units>0) slots.Add(TestItem(plate,slots.Count+1,units));
                if(full && bag==3) slots.Add(TestItem(purse,100,1));
                long expected=balance-initial+Math.Max(0,units-starting)*platePrice+
                    (bag>0?bagPrice:0)+(tongs>0?toolPrice:0);
                string label=String.Format("seed={0} step={1} {2} bag={3} tool={4} plates={5} cash={6}",
                    seed,step,full?"Tab":"container",bag,tongs,units,balance);
                trace.Add(label);
                try { app.CheckReading(label,full,balance,expected,slots.ToArray(),gear.ToArray()); }
                catch(Exception ex) { throw new Exception(String.Join(Environment.NewLine,trace),ex); }
            }
        }
        return steps*raids;
    }

    public static int Stress(int seed,int raids)
    {
        Init();
        int failures=0;
        Action<string,Func<int>> run=delegate(string name,Func<int> check) {
            try {
                int count=check();
                if(count<=0) throw new Exception("No cases ran");
                Console.WriteLine("PASS {0}: {1}",name,count);
            } catch(Exception ex) {
                failures++;
                Console.Error.WriteLine("FAIL {0}: {1}",name,ex);
            }
        };
        run("mixed inventory transitions",()=>CheckMixedStress(seed,raids));
        run("drop and replacement cases",CheckDropStress);
        run("coin cases",CheckCoinStress);
        run("bag capacity and lockbox cases",CheckBagStress);
        run("icon pixels",CheckIconPixels);
        run("hover pixels",CheckHoverPixels);
        run("scaled digits",CheckScalePixels);
        return failures;
    }
}
