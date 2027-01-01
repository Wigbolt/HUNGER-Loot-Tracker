// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    // Native frames named v<clip>-<milliseconds>.png. The pointer is a fixture.
    public static int CheckUnresolvedSlots(string root){
        Init();
        scale=1;
        var recipe=products.Single(p=>p.name=="Gunsmith Recipe - Volant");
        var family=sharedArt[recipe];
        using var app=new Loot();
        app.showGain.Checked=false;
        app.hoverEnabled.Checked=app.showPrices.Checked=true;
        app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
        app.inContainer=true;
        var prior=FixtureInput.Position;
        try{
            void Frame(int ms,int repeats=1){
                using var b=new Bitmap(Path.Combine(root,$"v12-{ms}.png"));
                FixtureInput.Position=new Point(626,519);
                for(int i=0;i<repeats;i++){
                    CachePixels(b);
                    app.visibleSlots.Clear();
                    if(!Header(b,88,168)){
                        Inspect(b,null,app.ObserveContainer,FixtureInput.Position);
                        if(!Header(b,1098,674) && !PouchAnchor(b,1314,139,true))throw new Exception("No pouch");
                        app.ObserveScrolledRecipe(b,FixtureInput.Position);
                    }
                    app.Live(b);
                }
            }
            Frame(141500,3);
            var before=data;
            if(!before.slots.Exists(e=>e.slot==11 && e.item?.name=="Heavy Ammunition" && e.count==13))
                throw new Exception("Missing insertion anchor");
            Frame(141950);
            Frame(142016);
            app.titleWork?.GetAwaiter().GetResult();
            if(data.slots.Any(e=>e.item==recipe) || app.netFinds.ContainsKey(recipe.name))
                throw new Exception("Hover alone credited a pickup");
            var proof=app.scrolledRecipe;
            if(proof is not {Repeated:true} || ResolveTitle(family,proof.Work.Result)!=recipe)
                throw new Exception("Scrolled recipe title not verified");
            // Advance the observation age without sleeping or re-running title OCR.
            long resumed=Environment.TickCount64;
            app.scrolledRecipe=proof with {Seen=resumed-700};
            Frame(142016);
            bool renewed=app.scrolledRecipe is {Repeated:true} latest && latest.Seen>=resumed && latest.Work==proof.Work;
            Console.WriteLine($"V12 repeated hover renewed={renewed}");
            proof=proof with {Seen=Environment.TickCount64};
            using(var moved=new Bitmap(Path.Combine(root,"v12-142250.png"))){
                CachePixels(moved);
                void Reject(RecipeProof test,string label,bool duplicate=false){
                    ReadPanel(moved,10,out var next);
                    app.ResolveTitleLoot(moved,before,next);
                    var roll=next.slots.Single(e=>e.slot==11);
                    if(roll.item!=null || roll.sharedIcon!=family || DocumentGap(next,before,family)!=roll.slot)
                        throw new Exception("Invalid negative control");
                    if(duplicate)next.slots.Add(new Entry{slot=20,count=1,sharedIcon=family});
                    app.scrolledRecipe=test;
                    app.CheckScrolledRecipe(moved,before,next);
                    if(roll.item!=null)throw new Exception("Guessed recipe on "+label);
                }
                Reject(proof with {Repeated=false},"single sighting");
                Reject(proof with {Seen=Environment.TickCount64-2000},"expired hover");
                Reject(proof with {Row=proof.Row+112},"scroll change");
                Reject(proof,"multiple insertions",true);
                using(var still=new Bitmap(Path.Combine(root,"v12-141950.png"))){
                    ReadPanel(moved,10,out var inserted);
                    app.ResolveTitleLoot(moved,before,inserted);
                    app.scrolledRecipe=proof;
                    CachePixels(still);
                    app.CheckScrolledRecipe(still,before,inserted);
                    if(inserted.slots.Single(e=>e.slot==11).item!=null)
                        throw new Exception("Source roll still visible");
                }
                // Simulate the last item leaving its slot, using an actual empty cell
                // from this frame. A covered cell in the same position is not evidence.
                foreach(bool empty in new[]{false,true}){
                    using var copy=new Bitmap(moved);
                    using(var g=Graphics.FromImage(copy)){
                        if(empty)g.DrawImage(moved,proof.Source,new Rectangle(1116,955,106,106),GraphicsUnit.Pixel);
                        else g.FillRectangle(Brushes.Black,proof.Source);
                    }
                    CachePixels(copy);
                    app.visibleSlots.Clear();
                    Inspect(copy,null,app.ObserveContainer,FixtureInput.Position);
                    app.scrolledRecipe=proof;
                    app.ObserveScrolledRecipe(copy,FixtureInput.Position);
                    ReadPanel(copy,10,out var inserted);
                    app.ResolveTitleLoot(copy,before,inserted);
                    app.CheckScrolledRecipe(copy,before,inserted);
                    var item=inserted.slots.Single(e=>e.slot==11).item;
                    if(item!=(empty?recipe:null))throw new Exception(empty?"Empty source lost recipe":"Covered source credited recipe");
                }
                if(!renewed)throw new Exception("Repeated hover lost freshness or restarted recognition");
                app.scrolledRecipe=proof;
            }
            Frame(142250,2);
            Frame(142500,2);
            var dest=data.slots.Single(e=>e.slot==11);
            if(dest.item!=recipe || dest.sharedIcon!=family || dest.count!=1)
                throw new Exception("Verified scrolled recipe transfer lost");
            foreach(int ms in new[]{143500,145500,149500,200500,203500,206500,210500,216500,309500,310500}){
                Frame(ms,2);
                var roll=data.slots.Single(e=>e.sharedIcon==family);
                if(data.full!=(ms>=300000) || roll.item!=recipe || roll.slot!=(ms<200000?11:12) || roll.count!=1)
                    throw new Exception("Lost or duplicated transfer at "+ms);
                if(!app.netFinds.TryGetValue(recipe.name,out var find) || find.quantity!=1 || find.value!=6500)
                    throw new Exception($"V12 credit at {ms} was {find?.quantity} worth {find?.value}, expected one at 6500");
                Console.WriteLine($"V12 {ms} slot {roll.slot} {roll.item.name}");
            }
        }finally{FixtureInput.Position=prior;}
        // The native ultrawide inventory sits on the left edge. Neither clip
        // supplies a title. Test later confirmation on a separate synthetic copy.
        foreach(string id in new[]{"v23-5500","v23-6500","v23-7500","v25-102500"}){
            using var raw=new Bitmap(Path.Combine(root,id+".png"));
            using var bag=NormalizeShot(raw);
            bag.Tag=null;
            CachePixels(bag);
            ReadPanel(bag,12,out var read);
            var priorBag=new Reading{valid=true,full=true,capacity=read.capacity};
            app.ResolveTitleLoot(bag,priorBag,read);
            var roll=read.slots.Single(e=>e.slot==8);
            if(!read.valid || roll.item!=null || roll.sharedIcon!=family ||
               !read.slots.Any(e=>e.slot==7 && e.item?.name=="Heavy Ammunition" && e.count==9) ||
               !read.slots.Any(e=>e.slot==9 && e.item?.name=="Ornate Cushion"))
                throw new Exception(id+" unresolved roll or neighbours");
            var copy=new Reading{valid=true,full=true,capacity=read.capacity};
            var later=new Entry{bounds=roll.bounds,slot=roll.slot,sharedIcon=family,count=1};
            copy.slots.Add(later);
            var example=family.First(p=>p!=recipe && ResolveTitle(family,p.name)==p);
            var exact=new TitleLoot(example,family,roll.bounds,false,Environment.TickCount64);
            app.ResolveSlotNames(read,copy,exact with {Source=Rectangle.Empty},null);
            if(later.item!=null)throw new Exception(id+" stale title");
            app.ResolveSlotNames(read,copy,exact,null);
            if(later.item!=example || roll.item!=null)throw new Exception(id+" delayed title");
            Console.WriteLine(id+" unresolved, synthetic title accepted only at its source");
        }
        Console.WriteLine("PASS scrolled recipe, rejection guards, unknowns and late confirmation");
        return 0;
    }
}
