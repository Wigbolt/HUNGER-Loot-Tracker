// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    public static void DetailsChecks(){
        Init();
        CheckLootArchive();
    }
    static void CheckLootArchive(){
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
