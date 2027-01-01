// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    static void CheckStorageTooltip(StorageScan scan,Bitmap page){
        var prior=scan.Analyze(page,false);
        var (id,p)=prior.Visible.First(v=>v.At.X>=739 && v.At.Y>387 &&
            !sharedArt.ContainsKey(products.First(item=>item.name==prior.Read[v.Id].Name)));
        var stock=prior.Read[id];
        var item=products.First(item=>item.name==stock.Name);
        var hover=new Entry{slot=-1,item=item,count=stock.Units,bounds=new(p,new(106,106))};
        using var covered=new Bitmap(page);
        using(var g=Graphics.FromImage(covered)){
            g.FillRectangle(Brushes.White,p.X+1,p.Y+10,2,90);
            g.FillRectangle(Brushes.Black,p.X+110,275,covered.Width-p.X-110,1016);
        }
        var result=scan.Analyze(covered,false,hover);
        if(result is not {Partial:true} || result.Titled!=id || result.Read.Count!=1)
            throw new Exception($"Covered scrollbar changed ledger evidence {id} {stock.Name} {result?.Titled} {scan.Blocked}");
        var marks=HoverQuestSlots(scan,result,prior,hover,p,0,1).ToArray();
        if(marks.Length<2 || !marks.Any(s=>s.Name==stock.Name && s.Bounds==hover.bounds) ||
            marks.Any(s=>s.Bounds.X>p.X || !StorageScan.StorageRims(covered,s.Bounds.X,s.Bounds.Y)))
            throw new Exception("Tooltip hid exposed marks or revealed covered cells");
        Console.WriteLine($"PASS covered scrollbar, {marks.Length} visible markers and one titled item");
    }
    static void CheckStorageQuestSlots(){
        var scan=new StorageScan();
        var stock=new Stock("Test",1,100);
        var page=new Shelf(2,100,new());
        page.Observe(11,new(67,387),stock);
        page.Unread[12]=new(179,387);
        QuestSlot[] Marks(Shelf frame)=>StorageQuestSlots(scan,frame,320,.75f).ToArray();
        scan.Merge(page);
        if(Marks(page).Length!=0)throw new Exception("Stash marker before confirmation");
        scan.Markers(page);
        scan.Merge(page);
        if(scan.Markers(page).Single()!=page.Unread[12] || Marks(page).Single().Bounds!=new Rectangle(370,290,80,80))
            throw new Exception("Scaled stash marker alongside red alert");
        var hover=new Entry{slot=-1,count=1,item=new(){name=stock.Name},bounds=new(67,388,106,106)};
        QuestSlot[] Under(Shelf next)=>HoverQuestSlots(scan,next,page,hover,new(90,420),320,.75f).ToArray();
        if(!Under(null).SequenceEqual(Marks(page)) ||
           HoverQuestSlots(scan,null,null,hover,new(90,420),320,.75f).Any() ||
           HoverQuestSlots(scan,null,page,hover,new(180,420),320,.75f).Any())
            throw new Exception("Only fresh matching hover may bridge a covered scrollbar");
        hover.slot=1;
        if(!Under(null).SequenceEqual(Marks(page)))throw new Exception("Icon hover lost under covered thumb");
        var weapons=new StorageScan(weapons:true);
        var weaponPage=new Shelf(1,5,new());
        weaponPage.Observe(1,new(67,275),stock);
        weapons.Merge(weaponPage);
        weapons.Merge(weaponPage);
        var weapon=new Entry{item=hover.item,slot=1,count=1,bounds=new(67,275,218,106)};
        if(HoverQuestSlots(weapons,null,weaponPage,weapon,new(260,300),0,1).Single().Bounds!=weapon.bounds)
            throw new Exception("Weapon icon hover lost under covered thumb");
        weapon.slot=2;
        if(HoverQuestSlots(weapons,null,weaponPage,weapon,new(260,300),0,1).Any())
            throw new Exception("Equipment treated as stash hover");
        var unread=new Shelf(2,100,new());
        unread.Unread[11]=new(67,387);
        if(!Under(unread).SequenceEqual(Marks(page)))throw new Exception("Confirmed hover over unread stack");
        hover.count++;
        if(Under(null).Length!=0 || Under(unread).Length!=0)throw new Exception("Conflicting stack size");
        hover.count--;
        hover.bounds.Offset(0,112);
        if(HoverQuestSlots(scan,null,page,hover,new(90,532),320,.75f).Any())throw new Exception("Moved hover");
        hover.bounds.Offset(0,-112);
        var target=Marks(page).Single();
        if(!SameStashTarget(target,new(new(370,291,80,79),stock.Name)) ||
            SameStashTarget(target,new(new(370,293,80,80),stock.Name)) ||
            SameStashTarget(target,new(target.Bounds,"Other")))
            throw new Exception("Dwell jitter guard");
        if(WheelMovesMarkers(true,new(1360,420)) || !WheelMovesMarkers(true,new(1199,420)) ||
            !WheelMovesMarkers(false,new(1360,420)))throw new Exception("Wrong scroll panel");
        var covered=new Shelf(2,100,new()){Partial=true,Titled=11};
        covered.Observe(11,new(67,315),stock);
        covered.Unread[11]=new(67,315);
        scan.Merge(covered);
        if(Marks(covered).Single().Bounds.Top!=236 || Marks(null).Length!=0 ||
            Marks(new Shelf(2,100,new()){Partial=true}).Length!=0)
            throw new Exception("Only a visible titled slot may follow scroll under a covered scrollbar");
        var moved=new Shelf(2,100,new());
        moved.Observe(11,new(67,315),new("Other",1,100));
        if(Marks(moved).Length!=0 || Under(moved).Length!=0)throw new Exception("Contradictory item");
        scan.Current.Cached.Add(11);
        if(Marks(page).Length!=0 || Under(null).Length!=0)throw new Exception("Estimated stash marker");
    }
}
