// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    public static void DetailsChecks(){
        Init();
        CheckPartialPickups();
        CheckLootArchive();
    }
    static void CheckPartialPickups(){
        using var app=new Loot();
        app.showGain.Checked=false;
        var empty=Array.Empty<Entry>();
        app.CheckReading("start",true,0,0,empty);
        var garlic=TestItem("Gathering Garlic",1,1);
        var packing=TestItem("Packing List",3,1);
        var family=sharedArt[garlic.item];
        if(family!=sharedArt[packing.item])throw new Exception("Document fixture changed");
        garlic.sharedIcon=packing.sharedIcon=family;
        garlic.bounds=new Rectangle(1116,731,106,106);
        packing.bounds=new Rectangle(1340,731,106,106);
        var old=new Reading{valid=true,capacity=5};
        old.slots.AddRange(new[]{garlic,TestItem("Crude Ammunition",2,8),packing});
        void VerifyRemoval(bool keep,int ammoCount=8){
            var next=new Reading{valid=true,capacity=5};
            var dest=new Entry{slot=1,count=1,bounds=garlic.bounds,sharedIcon=family};
            next.slots.AddRange(new[]{dest,TestItem("Crude Ammunition",2,ammoCount)});
            app.ResolveSlotNames(old,next,null,null);
            if(dest.item!=(keep?garlic.item:null))throw new Exception("Shared document removal");
        }
        VerifyRemoval(false);
        app.RememberDocumentPress(old,garlic,garlic.bounds.Location,Environment.TickCount64);
        VerifyRemoval(false);
        app.RememberDocumentPress(old,packing,packing.bounds.Location,Environment.TickCount64-1000);
        VerifyRemoval(false);
        app.RememberDocumentPress(old,packing,packing.bounds.Location,Environment.TickCount64);
        VerifyRemoval(false,7);
        VerifyRemoval(true);
        VerifyRemoval(true);
        app.EndContainer();
        VerifyRemoval(false);
        Console.WriteLine("PASS identical artwork, verified last-slot click, movement, expiry and close");
        var unknown=new Entry{slot=1,count=1};
        var ammo=TestItem("Crude Ammunition",2,8);
        var more=TestItem("Crude Ammunition",2,18);
        var bone=TestItem("Bone Char",3,13);
        app.CheckReading("documents",true,0,55,new[]{garlic,ammo,packing});
        app.CheckReading("unreadable",false,0,24,new[]{unknown,ammo});
        app.CheckReading("new stack",false,0,115,new[]{unknown,ammo,bone});
        app.CheckReading("repeat",false,0,115,new[]{unknown,ammo,bone});
        app.CheckReading("obscured",false,0,24,new[]{unknown,ammo});
        app.CheckReading("same stack",false,0,115,new[]{unknown,ammo,bone});
        app.CheckReading("growth",false,0,54,new[]{unknown,more});
        app.CheckReading("empty",true,0,0,empty);
        int Added(string name)=>app.pickupCounts.GetValueOrDefault(name)?.Added??0;
        if(Added("Bone Char")!=13 || Added("Crude Ammunition")!=18 || Added("Gathering Garlic")!=1)
            throw new Exception($"Recorded Bone Char {Added("Bone Char")}, ammo {Added("Crude Ammunition")}");
        var archive=BuildLootList(new Expedition(),null,0,false,app.pickupCounts);
        if(archive.Items.Single(i=>i.Name=="Bone Char")!=new LootItem("Bone Char",13,0,0,7,0))
            throw new Exception("Removed stack missing from archive");
        app.CheckReading("new pickup after confirmed removal",true,0,91,new[]{bone});
        app.CheckReading("move",true,0,91,new[]{TestItem("Bone Char",100,13)});
        if(Added("Bone Char")!=26)throw new Exception("Re-pick or transfer counted incorrectly");
        using var transfer=new Loot();
        transfer.showGain.Checked=false;
        transfer.CheckReading("baseline",true,0,0,empty);
        transfer.CheckReading("both documents",true,0,55,new[]{garlic,ammo,packing});
        transfer.CheckReading("hidden lockbox",false,0,55,new[]{garlic,ammo});
        if(!data.provisional || !data.cachedBox)throw new Exception("Missing transfer fixture");
        transfer.CheckReading("pickup while checking transfer",false,0,146,new[]{garlic,ammo,bone});
        if(!data.provisional || transfer.pickupCounts["Bone Char"].Added!=13 ||
            transfer.pickupCounts["Packing List"].Added!=1)throw new Exception("Unrelated stack lost during transfer");
        transfer.CheckReading("resolved",true,0,146,new[]{garlic,ammo,bone,TestItem("Packing List",100,1)});
        if(transfer.pickupCounts["Packing List"].Added!=1 || transfer.pickupCounts["Bone Char"].Added!=13)
            throw new Exception("Provisional lockbox affected pickup history");
        transfer.CheckReading("quantity missing",true,0,138,new[]{garlic,ammo,TestItem("Bone Char",3,-1)});
        transfer.CheckReading("quantity returns",true,0,138,new[]{garlic,ammo,bone});
        if(transfer.pickupCounts["Bone Char"].Added!=13)throw new Exception("Held quantity double counted");
        Console.WriteLine("PASS partial pickup archive, growth, occlusion, re-pick and transfer");
    }
    static void CheckPartialLootSheet(){
        const string name="Charon's Oyster";
        var seen=new Dictionary<string,PickupCount>{{name,new(){Added=1,Unit=75000}}};
        foreach(var result in new[]{"Died","Extracted"}){
            var run=Expedition.Parse($"Run-abcd|{result}|26|26|121|True");
            var list=BuildLootList(run,null,null,false,seen);
            var row=list.Items.Single();
            if(!MatchesLoot(list,run) || row.Picked!=1 || row.Unit!=75000 || row.Value!=0 ||
               LootSheetEnd(run,row)!=(null,null,"Unverified"))
                throw new Exception("Unverified pickup shown as lost");
            run.partial=false;
            if(LootSheetEnd(run,row)!=(0,0,"No longer held"))throw new Exception("Confirmed removal hidden");
            run.partial=true;
            run.value+=75000;
            run.finds.Add(new FindValue{name=name,quantity=1,value=75000});
            list=BuildLootList(run,name,75000,false,seen);
            if(!MatchesLoot(list,run) || LootSheetEnd(run,list.Items.Single())!=(1,1,null))
                throw new Exception("Confirmed lockbox item hidden");
        }
    }
    static void CheckLootArchive(){
        CheckPartialLootSheet();
        using var app=new Loot();
        string root=Path.GetDirectoryName(positionFile);
        Directory.CreateDirectory(Path.Combine(root,"Logs"));
        app.logFile=Path.Combine(root,"Logs","Run-20261215-140001-123-"+Guid.NewGuid().ToString("N")+".txt");
        app.CheckReading("start",true,0,0,Array.Empty<Entry>());
        var cake=TestItem("Powder Cake",1,2);
        var food=TestItem("Thin Gruel",2,1);
        var ore=TestItem("Copper Ore",3,5);
        var rye=TestItem("Rye",4,13);
        long value=cake.item.price*2+ore.item.price*5+rye.item.price*13+26;
        app.CheckReading("gains",true,26,value+food.item.price,new[]{cake,food,ore,rye});
        cake.slot=100;
        app.CheckReading("eat and transfer",true,26,value,new[]{cake,ore,rye});
        app.CheckReading("repeat",true,26,value,new[]{cake,ore,rye});
        app.runStarted=DateTime.UtcNow.AddSeconds(-200);
        app.raidLocation=Bridge;
        app.party=1;
        app.cause="Shambler";
        app.FinishRun(DialogResult.No,DateTime.UtcNow);
        app.ApplyGameTime(3);
        app.FlushPng();
        app.hubPerf.Drain();
        var run=app.journal[0];
        var path=app.lastReport;
        app.recentList=null;
        using var card=app.ReportImage(path,out var rebuilt,out var list);
        if(list?.Version!=1 || list.Items.Length!=4 || list.BoxValue!=cake.item.price*2 ||
            list.Items[0]!=new LootItem("Powder Cake",2,2,2,cake.item.price,cake.item.price*2) ||
            list.Items.Single(i=>i.Name=="Thin Gruel")!=new LootItem("Thin Gruel",1,0,0,food.item.price,0) ||
            list.Items.Sum(i=>i.Value)+26!=value)throw new Exception("Loot archive "+System.Text.Json.JsonSerializer.Serialize(list));
        var many=list with {Items=Enumerable.Repeat(list.Items,20).SelectMany(items=>items).ToArray()};
        foreach(int height in new[]{672,728,1040,1400}){
            using var view=app.ReportPreview(card,rebuilt,many,height);
            using var shortView=app.ReportPreview(card,rebuilt,list with {Items=list.Items[..1]},height);
            var sheet=view.Controls.OfType<LootSheet>().Single();
            var picture=view.Controls.OfType<PictureBox>().Single();
            var bar=sheet.Controls.OfType<RaidScroll>().Single();
            if(view.AutoScroll || view.Height>height || view.Size!=shortView.Size ||
               shortView.Controls.OfType<LootSheet>().Single().Controls.Count!=0 ||
               picture.Bottom!=sheet.Top || bar.Top<=0 || bar.Bottom!=sheet.Height)
                throw new Exception("Loot viewport geometry");
            using var holder=new Panel{Size=view.ClientSize};
            holder.Controls.Add(sheet);
            holder.CreateControl();
            using var page=new Bitmap(sheet.Width,sheet.Bottom);
            picture.DrawToBitmap(page,picture.Bounds);
            sheet.DrawToBitmap(page,sheet.Bounds);
            if(height==1040)page.Save(Path.Combine(root,"LootPreview.png"),System.Drawing.Imaging.ImageFormat.Png);
            if(page.GetPixel(bar.Left+6,sheet.Top+bar.Top+4).ToArgb()!=AtlasGold.ToArgb())
                throw new Exception("Missing loot scrollbar");
            bar.scroll(999);
            if(bar.first!=bar.total-bar.capacity)throw new Exception("Last item unreachable");
            bar.scroll(-1);
            if(bar.first!=0)throw new Exception("First item unreachable");
            var shortSheet=shortView.Controls.OfType<LootSheet>().Single();
            var hidden=(RaidScroll)typeof(LootSheet).GetField("bar",System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).GetValue(shortSheet);
            if(hidden.IsHandleCreated || !bar.IsHandleCreated)throw new Exception("Loot scrollbar handles");
            shortView.Dispose();
            holder.Dispose();
            if(!hidden.IsDisposed || !bar.IsDisposed)throw new Exception("Loot scrollbar disposal");
        }
        run.finds.Clear();
        var legacy=Path.ChangeExtension(path,".fixture");
        File.WriteAllLines(legacy,new[]{
            "  BASELINE  inventory=0  loot=0",
            "  AUTO  inventory=1  loot=1",
            "  SLOT L* | Powder Cake x 2 @ 500c | 1000",
            "  SLOT 1 | Copper Ore x 5 @ 15c | 75",
            "  SLOT 2 | Rye x 13 @ 3c | 39",
            "  REPORT "+run.Record()});
        RecoverFinds(run,legacy,out var boxed);
        File.Delete(legacy);
        var recovered=BuildLootList(run,boxed,run.protectedLoot,true);
        if(recovered.Items.Length!=3 || recovered.Items[0].Box!=2 || recovered.Items.Any(i=>i.Picked!=null))
            throw new Exception("Legacy report recovery");
        if(MatchesLoot(list with {BoxValue=1},run))throw new Exception("Bad lockbox accepted");
        File.WriteAllText(LootPath(path),"{");
        if(app.LoadLoot(path,run)!=null)throw new Exception("Invalid archive accepted");
        app.RemoveSavedRun(run);
        if(File.Exists(path)||File.Exists(LootPath(path))||app.pickupCounts.Count!=0)throw new Exception("Archive cleanup");
        Console.WriteLine("PASS loot archive, lockbox, consumed item, preview, invalid data and deletion");
    }
}
