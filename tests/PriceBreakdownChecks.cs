// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    public static int CraftBench(){
        FixtureInput.GuardBenchmark();
        Init();
        CheckPriceBreakdown();
        return 0;
    }
    static void CheckPriceBreakdown(){
        using var app=new Loot();
        using var panel=app.prices;
        if(Environment.GetEnvironmentVariable("HB_CRAFT_PREPARE")=="1"){
            var clock=System.Diagnostics.Stopwatch.StartNew();
            panel.PrepareWindow();
            System.Threading.Tasks.Task.Run(PrepareScanner).GetAwaiter().GetResult();
            Console.WriteLine("Preparation ms "+clock.Elapsed.TotalMilliseconds);
        }
        using var bitmap=new Bitmap(1006,1100);
        using var g=Graphics.FromImage(bitmap);
        foreach(string name in new[]{"Polished Firing Pin","Sharp Screws","Silver Key","Sharp Screws"})
            panel.shown.Add(new TagPrice{x=395+112*panel.shown.Count,y=533,width=106,qty=1,
                product=products.Find(p=>p.name==name)});
        panel.SetCanvas(new Rectangle(-25000,0,1006,950));
        foreach(int x in new[]{430,430,535,645,430,0}){
            app.pricing.Start(panel);
            try{
                panel.SelectCraft(new Point(x,550),true);
                panel.Height=x==645?900:1100;
                panel.RequestPaint(false);
                app.pricing.same=4;
                using(new PriceStep(Part.Paint))panel.PaintPrices(g);
            }finally{app.pricing.End(app);}
        }
        app.priceLog.Flush(true);
        var path=Path.Combine(Path.GetDirectoryName(positionFile),"Logs",HubPerformance.TraceName("prices"));
        var rows=File.ReadAllLines(path);
        foreach(string field in new[]{"TotalFrame","TotalCaption","TotalMoney","CraftLayout","CraftPaint","ResourceInit"})
            if(!rows.Any(line=>line.Contains(" "+field+"=")))throw new Exception("Missing "+field);
        if(rows.Count(line=>line.Contains(" ResourceInit="))!=2)
            throw new Exception("Returning to the first hover rebuilt its bitmap");
        if(Environment.GetEnvironmentVariable("HB_CARDS") is string dir)
            File.Copy(path,Path.Combine(dir,"hover.txt"),true);
        Console.WriteLine("PASS four stable slots, resize, material hover transitions and price diagnostics");
    }
}
