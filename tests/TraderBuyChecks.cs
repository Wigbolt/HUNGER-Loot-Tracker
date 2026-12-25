// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

partial class Loot {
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
        Console.WriteLine("PASS trader purchase comparison, restock, rank, badge, amount and percentage");
        return 0;
    }
}
