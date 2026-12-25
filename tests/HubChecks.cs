// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
partial class Loot {
    partial class PriceLayer {
        public bool CheckSource(Entry source)=>PrepareHub(source,true) && InHubPath(true,card.Location);
        public void CheckHubRecipes(){
            var flour=products.Find(p=>p.name=="Flour");
            var savedScale=scale;
            int cases=0;
            try{
                foreach(float zoom in new[]{.75f,.9f,1f,1.5f}){
                    scale=zoom;
                    using var canvas=new Bitmap((int)(860*scale),(int)(430*scale));
                    using var g=Graphics.FromImage(canvas);
                    foreach(bool full in new[]{true,false})
                    foreach(int x in full?new[]{107,1339}:new[]{1116,2124})
                    foreach(int y in full?new[]{224,672,896}:new[]{731,955,1291}){
                        var entry=new Entry{bounds=new Rectangle(x,y,106,106),item=flour,count=10};
                        if(!PrepareHub(entry,full) || !PaintHub(g) || selection!=-1)
                            throw new Exception("Missing or stale Chateau recipes");
                        if(!InHubPath(full,new Point(x+53,hubAbove?y-25:y+130)) ||
                           InHubPath(!full,card.Location) || InHubPath(full,new Point(x+112,y+53)))
                            throw new Exception("Incorrect Chateau hover path");
                        ToggleRecipe(4);
                        PaintHub(g);
                        if(!hubArea.Contains(details) || !hubArea.Contains(card) || details.IntersectsWith(entry.bounds) ||
                           !InHubPath(full,details.Location) || card.X<0 || card.Right>2560 ||
                           hubArea.Y<0 || hubArea.Bottom>1440 ||
                           (!full && details.IntersectsWith(new Rectangle(1098,674,36,36))))
                            throw new Exception("Chateau recipe outside panel");
                        if(!PrepareHub(entry,full) || selection!=4)throw new Exception("Lost recipe during refresh");
                        ToggleRecipe(4);
                        if(!details.IsEmpty)throw new Exception("Stale recipe details");
                        cases++;
                    }
                }
                CloseHub();
                if(InHubPath(false,Point.Empty) || !card.IsEmpty || craftItem!=null)
                    throw new Exception("Chateau recipe remained visible");
            }finally{scale=savedScale;}
            Console.WriteLine($"PASS Chateau recipes, {cases} scaled placements and recipe transitions");
        }
    }
    static void CheckHubHover(){
        CheckStash();
        using(var recipes=new PriceLayer())recipes.CheckHubRecipes();
        using var app=new Loot();
        app.autoStart=true;
        app.preparedDisplay=new Size(2560,1440);
        if(!app.CanPriceInHub)throw new Exception("Fresh hub hover");
        app.hoverEnabled.Checked=false;
        if(app.CanPriceInHub)throw new Exception("Hover disabled");
        app.hoverEnabled.Checked=true;
        app.overlayEnabled=false;
        if(app.CanPriceInHub)throw new Exception("Overlay hidden");
        app.overlayEnabled=true;
        app.ResetRun();
        if(app.HubOnly)throw new Exception("Manual start blocked");
        app.CheckReading("empty",true,0,0,new Entry[0]);
        app.CheckReading("sample",true,0,40,new[]{TestItem("Woodchips",1,20)});
        if(app.CanPriceInHub)throw new Exception("Live scan intercepted");
        app.hubPaused=true;
        if(!app.CanPriceInHub)throw new Exception("Hub pause");
        app.hubPaused=false;
        app.reported=true;
        if(!app.CanPriceInHub)throw new Exception("Report hover blocked");
        var oldData=data;
        var oldStart=app.start;
        var previous=app.previous;
        int reports=app.journal.Count;
        var cursor=new Point(150,262);
        var region=HubRegion(true,cursor,out int gear);
        using var tile=new Bitmap(222,110);
        if(Environment.GetEnvironmentVariable("PLATE_SAMPLE") is string plateFile){
            using var shot=new Bitmap(plateFile);
            var pt=new Point(492,270);
            var rect=HubRegion(true,pt,out int idx);
            using(var g=Graphics.FromImage(tile))g.DrawImageUnscaled(shot,2-rect.X,2-rect.Y);
            var art=IconFeatures(tile,114,2,false);
            var plate=HubItem(tile,rect,idx,pt);
            if(plate?.item.name!="Leather Armour Plate" || plate.count!=1 || plate.item.price!=272)
                throw new Exception("Chateau Leather Armour Plate hover");
            for(int step=0;step<40;step++){
                var test=(float[])art.Clone();
                double norm=0;
                foreach(int i in Batch.Active){
                    int x=i%20,y=i/20;
                    if(x<4 || x>15 || y<5 || y>14)test[i]*=.65f+step*.016f;
                    norm+=test[i]*test[i];
                }
                foreach(int i in Batch.Active)test[i]/=(float)Math.Sqrt(norm);
                if(Identify(tile,114,2,test,highlighted:true)!=plate.item)
                    throw new Exception("Leather pulse "+step);
            }
            foreach(var p in products)if(p!=plate.item && p.name.EndsWith("Armour Plate"))
                foreach(var template in p.variants)
                    if(Identify(tile,114,2,template,highlighted:true)==plate.item)
                        throw new Exception("False leather match "+p.name);
            Console.WriteLine("PASS Leather Armour Plate hover and alternative plates");
            using(var g=Graphics.FromImage(tile))g.Clear(Color.Transparent);
        }
        if(Environment.GetEnvironmentVariable("KEY_SAMPLE") is string file){
            using var shot=new Bitmap(file);
            var pt=new Point(823,271);
            var rect=HubRegion(true,pt,out int idx);
            using(var g=Graphics.FromImage(tile))g.DrawImageUnscaled(shot,2-rect.X,2-rect.Y);
            var entry=HubItem(tile,rect,idx,pt);
            if(entry?.item.name!="Bronze Key" || entry.count!=1 || entry.item.price!=460)
                throw new Exception("Bronze Key not priced on Chateau screenshot");
            var sample=IconFeatures(tile,2,2,false);
            for(int step=0;step<40;step++){
                var test=(float[])sample.Clone();
                double norm=0;
                foreach(int i in Batch.Active){
                    int x=i%20,y=i/20;
                    if(x<4 || x>15 || y<5 || y>14)test[i]*=.65f+step*.016f;
                    norm+=test[i]*test[i];
                }
                foreach(int i in Batch.Active)test[i]/=(float)Math.Sqrt(norm);
                if(Identify(tile,2,2,test,highlighted:true)!=entry.item)
                    throw new Exception("Key pulse "+step);
            }
            int checkedIcons=0;
            foreach(var p in products)if(p!=entry.item)foreach(var variant in p.variants){
                if(Identify(tile,2,2,variant,highlighted:true)==entry.item)
                    throw new Exception("False Bronze Key: "+p.name);
                checkedIcons++;
            }
            Console.WriteLine($"PASS KEY screenshot, 40 rim simulations, {checkedIcons} negative templates");
            int materials=0;
            using var panel=new PriceLayer();
            for(int j=0;j<7;j++){
                var location=new Point(160+j*112,277);
                var pair=HubRegion(true,location,out int index);
                using(var g=Graphics.FromImage(tile))g.DrawImageUnscaled(shot,2-pair.X,2-pair.Y);
                var source=HubItem(tile,pair,index,location);
                if(CraftRows(source?.item)==null)continue;
                var uses=CraftRows(source.item);
                if(!panel.CheckSource(source))
                    throw new Exception("Chateau recipe card unreachable");
                Console.WriteLine($"PASS Chateau screenshot {source.item.name} x{source.count}, {uses.Length} recipes");
                materials++;
            }
            if(materials==0)throw new Exception("No recipe material in Chateau fixture");
            using(var g=Graphics.FromImage(tile))g.Clear(Color.Transparent);
        }
        if(region.Location!=new Point(107,224) || gear!=-1 || HubItem(tile,region,gear,cursor)!=null)
            throw new Exception("Invalid hub target");
        if(!HubRegion(true,Point.Empty,out _).IsEmpty || !HubRegion(true,new Point(117,332),out _).IsEmpty)
            throw new Exception("Hover outside slots");
        string folder=Environment.GetEnvironmentVariable("HUB_CLIPS");
        if(folder!=null){
            Entry At(Bitmap b,bool full,int left,int top,Point point,Entry recent=null){
                var rect=HubRegion(full,point,out int idx);
                using(var g=Graphics.FromImage(tile))g.DrawImageUnscaled(b,left-rect.Left+2,top-rect.Top+2);
                return HubItem(tile,rect,idx,point,recent);
            }
            int visible=0,correct=0;
            Entry last=null;
            ClipTiles(Path.Combine(folder,"hover.raw"),440,380,(b,i)=>{
                if(!Header(b,36,68))return;
                visible++;
                var e=last=At(b,true,52,100,new Point(186,292),last);
                if(e?.item.name=="Woodchips" && e.count==20)correct++;
            });
            if(correct!=visible || visible<35)throw new Exception("Hover stability "+correct+"/"+visible);
            Console.WriteLine($"PASS Chateau hover clip {correct}/{visible} visible");

            ClipTiles(Path.Combine(folder,"bag.raw"),440,840,(b,i)=>{
                if(i==6){
                    var first=At(b,true,52,100,new Point(145,250),last);
                    var second=At(b,true,52,100,new Point(260,250));
                    var third=At(b,true,52,100,new Point(370,250));
                    if(first?.count!=14 || first.item.price!=3 || second?.count!=10 || third?.count!=20 ||
                       second.item.name!="Woodchips" || second.item!=third.item ||
                       At(b,true,52,100,new Point(215,250))!=null || At(b,true,52,100,new Point(150,720),last)!=null)
                        throw new Exception("Grid, divider or empty box");
                }
                if(i>=18 && i<=24){
                    var e=At(b,true,52,100,new Point(145,718));
                    var right=At(b,true,52,100,new Point(292,718));
                    if(e?.item.name!="Auster" || e.count!=1 || e.bounds.Width!=218 || right?.item!=e.item)
                        throw new Exception("Wide lockbox "+i);
                }
            });
            ClipTiles(Path.Combine(folder,"side.raw"),480,340,(b,i)=>{
                var e=At(b,false,1060,620,new Point(1150,770));
                if(e?.item.name!="Woodchips" || e.count!=10)throw new Exception("Side inventory");
            });
        }
        if(data!=oldData || app.start!=oldStart || app.previous!=previous || app.loot!=40 ||
           !app.reported || app.journal.Count!=reports)throw new Exception("Hub changed raid state");
        Console.WriteLine("PASS Chateau hover settings, manual start and raid state isolation");
        if(folder==null)return;
        using var raid=new Loot();
        using var frame=CreateCapture();
        using var scanner=new Scanner();
        using var stream=File.OpenRead(Path.Combine(folder,"live.raw"));
        raid.showGain.Checked=false;
        raid.ResetRun();
        raid.CheckReading("start",true,0,0,new[]{TestItem("Woodchips",1,20)},
            TestItem("Auster",1,1),TestItem("Silver Pocket",9,1));
        int seen=0;
        for(int i=0;i<40;i++){
            stream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(boundPixels.AsSpan()));
            CachePixels(frame);
            if(Header(frame,88,168)){
                raid.Live(frame,scanner.Read(frame,true,0).GetAwaiter().GetResult());
                var box=data.slots.Find(e=>e.slot==100);
                if(box?.item?.name=="Auster" && box.count==1 && box.bounds.Width==218)seen++;
            }
            cachedFrame=null;
        }
        if(seen<3 || raid.loot!=104 || !string.IsNullOrEmpty(raid.EndNote()))throw new Exception("Lockbox replay");
        Console.WriteLine($"PASS wide lockbox frames={seen} total={raid.loot}");

    }
}
