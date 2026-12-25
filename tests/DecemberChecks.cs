// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
partial class Loot {
    static void CheckDecemberClips(){
        using(var app=new Loot()){
            var now=DateTime.UtcNow;
            app.reported=app.autoReport=app.overlayEnabled=true;
            app.detailRun=app.pendingPreview=new Expedition{result="Died",id="Run-20261216-153401-000-b123"};
            app.previewUntil=now.AddMinutes(2);
            if(app.PreviewDue(now.AddSeconds(5)))throw new Exception("Premature timeout");
            app.party=1;
            if(!app.PreviewDue(now.AddSeconds(5)) ||
                app.PreviewDue(now.AddSeconds(6)))throw new Exception("Timeout or duplicate preview");
            app.pendingPreview=app.detailRun;
            app.party=0;
            app.ObserveCause("Waif",now);
            app.ObserveCause("Shambler",now.AddMilliseconds(450));
            if(app.cause!=null || app.PreviewDue(now.AddMilliseconds(450)))throw new Exception("Premature preview");
            app.ObserveCause("Shambler",now.AddMilliseconds(900));
            app.detailRun.cause=app.cause;
            if(app.PreviewDue(now.AddSeconds(10)))throw new Exception("Preview covered first screen");
            app.deathXp=true;
            if(app.cause!="Shambler" || !app.PreviewDue(now.AddSeconds(11)))throw new Exception("Missing preview");
            app.SaveDetails(app.detailRun);
            var copy=new Expedition{result="Died",id=app.detailRun.id};
            app.ReadDetails(copy);
            if(copy.cause!="Shambler")throw new Exception("Lost cause");
        }
        Console.WriteLine("PASS delayed death report, cause stability, persistence, timeout and duplicate guard");

        string folder=Environment.GetEnvironmentVariable("DECEMBER_CLIPS");
        if(folder==null)return;
        var raw=File.ReadAllBytes(Path.Combine(folder,"forest.raw"));
        using(var tile=new Bitmap(728,68)){
            int first=-1,last=-1;
            for(int i=0;i<raw.Length/(728*156);i++){
                for(int y=0;y<68;y++)for(int x=0;x<728;x++)tile.SetPixel(x,y,Color.FromArgb(0,raw[(i*156+88+y)*728+x],0));
                var map=SpawnMap(tile);
                if(map==null)continue;
                if(map!=Forest || i<40 || i>76)throw new Exception("Forest mismatch at "+i);
                if(first<0)first=i;
                last=i;
            }
            if(last-first<12)throw new Exception("Forest too brief");
            Console.WriteLine($"PASS Sombre Forest {first}..{last} at 10 fps");
        }
        raw=File.ReadAllBytes(Path.Combine(folder,"footer.raw"));
        using(var tile=new Bitmap(200,20)){
            for(int y=0;y<20;y++)for(int x=0;x<200;x++)tile.SetPixel(x,y,Color.FromArgb(0,raw[(y+2)*200+x],0));
            if(FooterMap(tile,true)!=Bridge || FooterMap(tile,false)!=null)throw new Exception("Footer");
        }
        int original=0;
        raw=File.ReadAllBytes(Path.Combine(folder,"location.raw"));
        using(var tile=new Bitmap(200,24)){
            for(int y=0;y<24;y++)for(int x=0;x<200;x++)tile.SetPixel(x,y,Color.FromArgb(0,raw[y*200+x],0));
            if(!IsForestLocation(tile))throw new Exception("Forest location");
        }
        raw=File.ReadAllBytes(Path.Combine(folder,"shambler.raw"));
        using(var tile=new Bitmap(240,64)){
            for(int y=0;y<64;y++)for(int x=0;x<240;x++)tile.SetPixel(x,y,Color.FromArgb(0,raw[y*240+x],0));
            if(ReadDeathCause(tile)!="Shambler")throw new Exception("Shambler screenshot mismatch");
            using(var g=Graphics.FromImage(tile))g.FillRectangle(Brushes.Black,0,0,240,24);
            if(ReadDeathCause(tile)!=null)throw new Exception("Missing header");
        }
        Console.WriteLine("PASS Shambler screenshot and missing heading");
        foreach(bool hold in new[]{false,true}){
            using var layer=new PriceLayer();
            using var frame=CreateCapture();
            using var stream=File.OpenRead(Path.Combine(folder,"powder.raw"));
            var ids=new HashSet<string>();
            int bad=0,held=0;
            for(int i=0;i<270;i++){
                for(int y=216;y<816;y++)stream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560,1024)));
                CachePixels(frame);
                var tags=Inspect(frame,layer.shown);
                if(hold && layer.KeepView(frame,tags,Point.Empty,false,1000+i*1000L/15))held++;
                else{
                    layer.shown=tags.FindAll(t=>ids.Contains(t.id));
                    ids.Clear();
                    foreach(var tag in tags)ids.Add(tag.id);
                }
                long total=0;
                foreach(var tag in layer.shown)if(tag.qty>0)total+=tag.price;
                if(i==80 && hold){
                    var fewer=tags.FindAll(t=>t.x!=563);
                    var pos=new Point(570,560);
                    long now=1000+i*1000L/15;
                    if(layer.KeepView(frame,fewer,pos,false,now+401))throw new Exception("Stale after timeout");
                    if(layer.KeepView(frame,fewer,pos,true,now+1))throw new Exception("Held on click");
                }
                if(i>=55 && total!=189){
                    bad++;
                    if(hold && bad<=14)Console.WriteLine($"{i} {total} {trace}");
                }
                cachedFrame=null;
            }
            if(!hold)original=bad;
            else if(bad>0 || original==0)throw new Exception($"Powder regression {bad}/{original}");
            Console.WriteLine($"Powder hold={hold} wrong frames={bad} held={held}");
        }
    }
}
