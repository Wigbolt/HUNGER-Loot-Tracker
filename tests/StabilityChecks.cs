// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    public static int CheckStability(string root){
        Init();
        using var app=new Loot();
        for(int mode=0;mode<2;mode++){
            int passed=0;
            for(int n=1;n<=99;n++){
                using var canvas=new Bitmap(26,23);
                void Digit(int digit,int right){
                    var points=glyphs[digit];
                    int dx=right-points.Max(p=>p.X),dy=3-points.Min(p=>p.Y);
                    foreach(var p in points)canvas.SetPixel(dx+p.X,dy+p.Y,Color.White);
                }
                Digit(n%10,25);
                if(n>=10)Digit(n/10,12);
                if(mode==1)for(int i=0;i<8;i++)canvas.SetPixel(i,i%3,Color.White);
                int seen=Amount(canvas,0,0,false);
                if(n==seen)passed++;
                else Console.Write($" {n}->{seen}");
            }
            Console.WriteLine($" counters {mode}: {passed}/99");
            if(passed!=99)throw new Exception("Stack counter regression");
        }
        if(string.IsNullOrEmpty(root))return 0;
        using(var loading=new Bitmap(Path.Combine(root,"farmLive.png")))
        using(var death=new Bitmap(Path.Combine(root,"deathLive.png")))
        using(var chest=new Bitmap(Path.Combine(root,"pegLive.png")))
        using(var game=NormalizeShot(chest)){
            Bitmap Detail(Bitmap source,Rectangle area){
                var origin=RaidOrigin(source.Size,area,2);
                var clip=CaptureBounds(area.X,area.Y,area.Width,area.Height,.9f);
                var pixels=new Rectangle(origin.X+(int)Math.Round(clip.X*.9),origin.Y+(int)Math.Round(clip.Y*.9),
                    (int)Math.Round(clip.Width*.9),(int)Math.Round(clip.Height*.9));
                using var crop=source.Clone(pixels,source.PixelFormat);
                var b=new Bitmap(area.Width,area.Height);
                using var g=Graphics.FromImage(b);
                Resample(g,crop,new RectangleF(clip.X-area.X,clip.Y-area.Y,clip.Width,clip.Height));
                return b;
            }
            using var map=Detail(loading,LoadingArea);
            using var cause=Detail(death,CauseArea);
            if(LoadingMap(map)!=Farm || BackgroundScene(loading)!=QueueView.Match ||
                ReadDeathCause(cause)!="Suicide")throw new Exception("Sarlat load or cause "+LoadingMap(map)+"/"+ReadDeathCause(cause));
            var tags=Inspect(game);
            if(!tags.Exists(t=>t.product.name=="Tent Peg" && CraftRows(t.product)!=null) ||
               !tags.Exists(t=>t.product.name=="Old Horseshoe"))throw new Exception("Chest crafting");
            Console.WriteLine("PASS 16:10 farm loading, death cause and Tent Peg crafting");
        }
        foreach(var (first,last,x,y,name,qty) in new[]{
            (3,19,1075,723,"Machinist Tongs",1),
            (19,23,1075,387,"Steel Armour Plate",1),
            (23,32,851,499,"Ceramic Armour Plate",4),
            (33,38,739,387,"Jacques Folly Key",1),
            (63,74,179,275,"Artificer Recipe - Ceramic Armour Plate",1),
            (114,122,403,1310,"Sharp Screws",20)
        }){
            int seen=0,right=0,live=0;
            for(int i=first;i<=last;i++){
                using var raw=new Bitmap(Path.Combine(root,$"tall{i:000}.png"));
                using var frame=NormalizeShot(raw);
                var p=new Point(x+53,y+53);
                if(!HighlightRim(frame,x,y))continue;
                float ratio=DisplayScale(raw.Size);
                var area=StashCrop(p,106,TallHud(raw.Size),StorageViewport(raw.Size));
                if(area.IsEmpty)throw new Exception("outside "+name);
                // The live hover crop can extend below the 1440-line normalized frame.
                var pixels=PhysicalBounds(area,ratio,Point.Empty);
                using var sample=raw.Clone(pixels,raw.PixelFormat);
                using var tile=new Bitmap(area.Width,area.Height){Tag=raw.Size};
                using(var g=Graphics.FromImage(tile))
                    Resample(g,sample,new RectangleF(pixels.X/ratio-area.X,pixels.Y/ratio-area.Y,
                        pixels.Width/ratio,pixels.Height/ratio));
                var e=StashRead(tile,area,p);
                seen++;
                if(first==63 || first==33){
                    var family=app.StashFamily(tile,2,54,false);
                    using var title=frame.Clone(TitleRegion(new Rectangle(x,y,106,106)),frame.PixelFormat);
                    var ink=TitleInk(title);
                    if(family==null || ink==null)continue;
                    var slot=new Rectangle(x,y,106,106);
                    var id=app.VerifyTitle(tile,slot,2,54,family,ink,i*333);
                    app.titleWork?.GetAwaiter().GetResult();
                    if(id!=null)live++;
                    id??=app.VerifyTitle(tile,slot,2,54,family,ink,i*333+140);
                    if(id!=null && id.item.name!=name)throw new Exception("Wrong title "+id.item.name);
                    if(id?.item.name==name)right++;
                }
                else if(e?.item.name==name && e.count==qty)right++;
                else Console.Write($" {i}={e?.item.name}/{e?.count}");
            }
            Console.WriteLine($" tall {name} {right}/{seen} immediate title={live}");
            if(right<(first switch{3=>13,19=>4,23=>7,33=>5,63=>10,_=>3}))throw new Exception(name);
        }
        foreach(var (first,last,x,y,offset,name,qty) in new[]{
            (120,146,403,387,180,"Hartwood",1),
            (120,161,1075,387,180,"Steel Armour Plate",1),
            (212,245,851,499,180,"Ceramic Armour Plate",4),
            (276,300,1075,723,620,"Machinist Tongs",1),
            (532,587,107,224,180,"Steel Armour Plate",1),
            (572,587,331,224,180,"Ceramic Armour Plate",4),
            (566,574,443,224,180,"Machinist Tongs",1)
        }){
            int seen=0,right=0,shift=0,stable=0;
            Entry prior=null;
            int lastRead=-10;
            for(int i=first;i<=last;i++){
                using var frame=new Bitmap(Path.Combine(root,$"h{i}.png"));
                if(!HighlightRim(frame,x,y-offset)){prior=null;continue;}
                var point=new Point(x+53,y+53);
                bool stash=y!=224;
                var crop=stash?StashCrop(point,106):Rectangle.Inflate(HubRegion(true,point,out _),2,2);
                using var tile=frame.Clone(new Rectangle(crop.X,crop.Y-offset,crop.Width,crop.Height),frame.PixelFormat);
                var e=stash?StashRead(tile,crop,point):HubItem(tile,Rectangle.Inflate(crop,-2,-2),-1,point);
                if(e!=null && (e.item.name!=name || e.count!=qty))throw new Exception("Incorrect hover "+i);
                if(e!=null)lastRead=i;
                prior=e??(stash && i-lastRead<=3?StashRead(tile,crop,point,prior):null);
                if(prior?.item.name==name && prior.count==qty)stable++;
                seen++;
                if(e?.item.name==name && e.count==qty){right++;if(e.bounds.Y!=y)shift++;}
                else Console.Write($" {i}={e?.item.name}/{e?.count}");
            }
            Console.WriteLine($" {first} {name} {right}/{seen} shift={shift} with recent={stable}");
            if(seen==0 || shift>0 || stable<seen-1)throw new Exception("Hover regression "+first);
        }
        int salt=0;
        foreach(var file in Directory.GetFiles(root,"salt*.png")){
            using var b=new Bitmap(file);
            int qty=Amount(b,75,78,false);
            if(Match(b,1,1,container:true)?.name!="Saltpetre")continue;
            if(qty==13)salt++;
            else if(qty>0)throw new Exception("Wrong Saltpetre count "+file);
        }
        Console.WriteLine($" Saltpetre {salt}");
        if(salt<28)throw new Exception("Saltpetre coverage dropped");
        using var after=new Bitmap(Path.Combine(root,"pitch.png"));
        using var before=new Bitmap(Path.Combine(root,"before.png"));
        var empty=Array.Empty<Entry>();
        app.CheckReading("empty",true,0,0,empty);
        var pitch=TestItem("Pitch",7,3);
        pitch.bounds=new Rectangle(1788,731,106,106);
        app.CheckReading("pitch",false,0,180,new[]{pitch});
        Console.WriteLine($"Before {app.VerifyPendingPickup(before)} after {app.VerifyPendingPickup(after)} grid {Header(after,1098,674)} pouch {PouchAnchor(after,1314,139)} item {Match(after,1788,731)} count {Amount(after,1862,808,false)}");
        if(Header(after,1098,674) || app.VerifyPendingPickup(before) || !app.VerifyPendingPickup(after))
            throw new Exception("Pickup confirmation");
        app.waitingPouch=true;
        app.cash=10000;
        if(app.VerifyPendingPickup(before) || !app.VerifyPendingPickup(after))
            throw new Exception("Pending baseline blocked covered pickup");
        app.waitingPouch=false;
        if(app.VerifyPendingPickup(after))throw new Exception("Unconfirmed coin gain ignored");
        app.cash=0;
        var liveReading=data;
        app.Open(Path.Combine(root,"before.png"));
        var result=app.FinalInventory(System.Windows.Forms.DialogResult.Yes,DateTime.UtcNow);
        if(app.filePreview==null || data!=liveReading || result.value!=180 ||
            result.finds.Single().name!="Pitch" || result.finds.Single().quantity!=3)
            throw new Exception("Opening an image replaced live loot");
        data.ambiguous=true;
        if(app.VerifyPendingPickup(after))throw new Exception("Ambiguous gain");
        data.ambiguous=false;
        app.ConfirmGain();
        if(app.VerifyPendingPickup(after) || app.confirmedLoot!=180)throw new Exception("Duplicate gain");
        app.CheckReading("next",false,0,268,new[]{pitch,TestItem("Torn Damask",8,1)});
        app.ConfirmGain();
        if(app.confirmedLoot!=268)throw new Exception("Combined gain");
        return 0;
    }
}
