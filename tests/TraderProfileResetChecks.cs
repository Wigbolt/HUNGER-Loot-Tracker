// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

partial class Loot {
    // Shared community list, independent local profiles. Run after catalog initialization.
    static void CheckProfileResetGuard(){
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var gold=new TraderQuote("Items",1,"Gold Key",1,2560);
        var here=new TraderSnapshot(now.AddMinutes(-1),"Live","Louis",1,now.AddHours(1),
            [gold,new("Items",2,"Silver Key",1,1260),new("Items",3,"Bronze Key",1,460)],[]);
        var expired=here with {Vendor="Eloise",Restock=now,Inventory=[gold with {Copper=2048}]};
        long until=now.AddMinutes(10).ToUnixTimeSeconds();
        PilotResult[] shared=[new("Eloise",1,until,120,2,[]),new("Eloise",4,until,120,2,[])];
        var main=new TraderRates();
        main.Add(here);
        main.Add(expired);
        if(main.Compare(here,now,shared) is not [{Vendor:"Eloise",Rank:1,Community:true},_])
            throw new Exception("Expired local offer blocked a later community cycle");
        foreach(int bid in new[]{2355,3533}){
            var visit=expired with {Rank=4,Seen=now.AddSeconds(1),Restock=now.AddMinutes(10),
                Inventory=[gold with {Copper=bid}]};
            var second=new TraderRates();
            second.Add(here);
            second.Add(visit);
            var hint=new TraderRates.LocalVisit(visit);
            if(second.Compare(here,now,shared).Length!=1 || hint.Allows(shared[1],now))
                throw new Exception("Future visit used as personal rank evidence");
            bool valid=bid==3533;
            if((second.Compare(here,visit.Seen,shared) is [{Rank:4,Community:true},_])!=valid ||
               hint.Allows(shared[1],visit.Seen)!=valid)
                throw new Exception("Local contradiction check at capture");
        }
    }
}
