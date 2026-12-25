// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Linq;

partial class Loot {
    static void CheckTraderEstimate(TraderSnapshot[] recordings){
        void Require(bool ok,string detail){
            if(!ok)throw new InvalidOperationException("Trader estimate: "+detail);
        }
        int seen=0,heldOut=0,skipped=0;
        bool Key(TraderQuote q)=>q.Name is "Bronze Key" or "Silver Key" or "Gold Key";
        foreach(var s in recordings){
            if(!s.InventorySeen){
                Require(TraderRoll(s)==null,"stock only");
                skipped++;
                continue;
            }
            var keys=s.Inventory.Where(Key).ToArray();
            int? roll=TraderRoll(s with {Inventory=keys,Stock=[]});
            Require(keys.Length==3 && roll.HasValue && TraderRoll(s)==roll,"three-key estimate "+s.Vendor);
            foreach(var q in s.Inventory.Where(q=>!Key(q))){
                Require(q.Copper.HasValue && TraderPrediction(q.Name,s.Rank,roll.Value)==q.Copper,s.Vendor+" "+q.Name);
                heldOut++;
            }
            seen++;
        }
        Require(seen==35 && heldOut==1365,"recording coverage");
        TraderQuote a=new("Items",1,"Bronze Key",5,460), b=new("Items",2,"Silver Key",1,1260),
            c=new("Items",3,"Gold Key",null,2560), cheap=new("Items",4,"Canvas Patch",1,7);
        var sample=new TraderSnapshot(default,"Synthetic","Test",1,null,[a,b,c],[]);
        int? Read(params TraderQuote[] bids)=>TraderRoll(sample with {Inventory=bids});
        Require(Read(a,b,c,cheap)==100 && Read(c,b,a)==100,"order and badges");
        Require(Read(a,b)==null && Read(a,b,a with {Slot=3})==null && Read(a,b,c with {Slot=1})==null,"independence");
        Require(Read(a,b,cheap)==null && Read(cheap with {Copper=8},a,b,c)==null,"weak evidence");
        Require(Read(a,b,c with {Copper=2561})==null && Read(a,b,c,b with {Slot=4,Copper=1261})==null,"conflict");
        Require(Read(a,b,c with {Copper=null})==null && Read(a,b,c with {Name="Unknown"})==null,"incomplete");
        Require(TraderRoll(sample with {InventorySeen=false})==null && TraderRoll(sample with {Rank=5})==null &&
            TraderRoll(sample with {Inventory=[],Stock=[a,b,c]})==null && TraderRoll(null)==null,"invalid source");
        foreach(string name in new[]{KeyLabel,"Gold Coin","Ambrose's Diary","Unknown",null})
            Require(TraderPrediction(name,1,100)==null,"unreliable identity");
        Require(TraderPrediction(a.Name,0,100)==null && TraderPrediction(a.Name,5,100)==null &&
            TraderPrediction(a.Name,1,79)==null && TraderPrediction(a.Name,1,121)==null,"bounds");
        Require(TraderPrediction("Heavy Ammunition",2,105)==220 && TraderPrediction("Drooler Jaw",3,105)==115 &&
            TraderPrediction("Powder Cake",2,98)==515,"half copper");
        for(int rank=1;rank<=4;rank++)for(int roll=80;roll<=120;roll++){
            TraderQuote Make(TraderQuote q,int price)=>q with {Copper=(price*roll*(95+5*rank)+5000)/10000};
            Require(TraderRoll(sample with {Rank=rank,Inventory=[Make(a,460),Make(b,1260),Make(c,2560)]})==roll,"rank/roll grid");
        }
        Console.WriteLine($"PASS trader estimates: {seen} rolls, {heldOut} held-out bids, {skipped} stock-only abstentions, synthetic tests");
    }
}
