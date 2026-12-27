// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static void CheckStashBid(){
        const string item="Heavy Ammunition";
        var now=DateTimeOffset.UtcNow;
        using var owner=new PreviewLauncher{
            storage=new(){Capacity=80,Used=1,Slots=new(){[1]=new(item,6,200)}},
            weaponStorage=new(){Capacity=30,Used=1,Slots=new(){[1]=new(item,2,200)}},
            marketSnapshot=new(){[item]=Enumerable.Range(1,24)
                .Select(i=>new Bid(item,213-i,1,now.AddMinutes(5),now)).ToList()}
        };
        using var panel=new TradePanel(owner,null,true,true);
        panel.CheckFocusedStash();
        Console.WriteLine("PASS stash bids resize, stock refresh and zero-stock quote on rescan");
    }

    sealed partial class TradePanel {
        public void CheckFocusedStash(){
            var failures=new List<string>();
            void Expect(bool ok,string label){if(!ok)failures.Add(label);}
            Size=new Size(780,540);
            ViewBids(stock.Single());
            Expect(available==6 && quantity==6,"opening quantity");
            levelOffset=levels.Length-LevelCount;
            Size=new Size(1600,1080);
            Expect(levelOffset==levels.Length-LevelCount,"resize left blank rows");
            void Scan(int units,long expected){
                owner.storage=new(){Capacity=80,Used=units==0?0:1};
                if(units>0)owner.storage.Slots[1]=new(selected,units,200);
                Reload();
                Expect(stockLimit==units && available==Math.Min(24,units) && quantity==expected,
                    $"stock {units}: got {stockLimit}, {quantity}/{available}, wanted {expected}");
            }
            Scan(3,3);
            Scan(15,12);
            SetQuantity(5);
            Scan(18,5);
            Scan(2,2);
            Scan(0,0);
            Expect(SliderH==0 && chosen?.Price==212 && levels.Length==24 &&
                MarketRules.QuoteOrders(levels,chosen.Side,quantity)==(0,0),"zero stock quote or hidden bids");
            foreach(int width in new[]{600,1100,1600}){
                Size=new Size(width,760);
                using var canvas=new Bitmap(Width,Height);
                DrawToBitmap(canvas,ClientRectangle);
                Expect(levelOffset<=Math.Max(0,levels.Length-LevelCount) && quantity==0,"empty resize");
            }
            Scan(30,5);
            Expect(BackToStorage() && StorageList && stock.Single().Units==30,"return to list");
            SelectStorage(true);
            ViewBids(stock.Single());
            Expect(stockLimit==2 && quantity==2,"weapon tab");
            owner.weaponStorage.Slots[2]=new(selected,7,200);
            Reload();
            Expect(stockLimit==9 && quantity==9,"second stack on weapon tab");
            if(failures.Count>0)throw new Exception(string.Join(", ",failures));
        }
    }
}
