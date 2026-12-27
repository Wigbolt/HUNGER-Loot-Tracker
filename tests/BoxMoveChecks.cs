// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static void BoxMoveChecks(){Init();CheckBoxMove();}

    // Two distinct titles with identical artwork. Moving the first ordinary
    // item to the lockbox compacts the bag and reuses the first title's slot.
    static void CheckTitleShift(){
        using var app=new Loot();
        app.showGain.Checked=false;
        var errors=new System.Collections.Generic.List<string>();
        var recipes=new[]{TestItem("Gunsmith Recipe - Longboy",1,1).item,TestItem("Metallurgist Recipe - Club",2,1).item};
        var variants=products.Where(p=>p.name=="The Erosion of Conscience").OrderBy(p=>p.price).ToArray();
        foreach(var pair in new[]{recipes,variants,variants.Reverse().ToArray()}){
            var family=sharedArt[pair[0]];
            if(pair.Length!=2 || family!=sharedArt[pair[1]] || pair[0].price==pair[1].price)
                throw new Exception("Invalid title-shift fixture");
            Entry Roll(int i)=>new(){slot=i,count=1,sharedIcon=family,
                bounds=new Rectangle(i==100?107:107+(i-1)*112,i==100?896:224,106,106)};
            Reading Scan(bool boxed){
                var r=new Reading{valid=true,full=true,capacity=21,lockboxVisible=true,slingVisible=true};
                int i=boxed?1:2;
                if(!boxed)r.slots.Add(TestItem("Apple Pie",1,1));
                r.slots.AddRange([Roll(i),Roll(i+1),TestItem("Crude Ammunition",i+2,8)]);
                if(boxed)r.slots.Add(TestItem("Apple Pie",100,1));
                return r;
            }
            void Accept(Reading old,Reading next){
                if(app.ResolveSlotNames(old,next,app.pendingTitleLoot,null))app.pendingTitleLoot=null;
                // Live reads the equipped slots only after title resolution.
                next.equipped.Add(TestItem("Silver Pocket",9,1));
                app.Sections(next);
            }
            void Check(Reading r,string label,params Product[] expected){
                var actual=r.slots.Where(e=>e.sharedIcon==family).Select(e=>e.item).ToArray();
                if(!actual.SequenceEqual(expected))
                    errors.Add($"{label} {pair[0].price}/{pair[1].price} got {string.Join("/",actual.Select(p=>p?.price.ToString()??"?"))}");
            }
            foreach(bool boxed in new[]{false,true}){
                app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
                var old=Scan(boxed);
                for(int i=0;i<2;i++){
                    var source=old.slots.Where(e=>e.sharedIcon==family).ElementAt(i);
                    app.RememberTitleLoot(new Entry{slot=-1,count=1,item=pair[i],bounds=source.bounds},false);
                    var next=Scan(boxed);
                    Accept(old,next);
                    old=next;
                }
                Check(old,"verified",pair);
                var previous=old.slots.First(e=>e.slot==2);
                app.RememberTitleLoot(new Entry{slot=-1,count=1,item=previous.item,bounds=previous.bounds},false);
                var moved=Scan(!boxed);
                Accept(old,moved);
                Check(moved,boxed?"withdraw":"deposit",pair);
                var repeat=Scan(!boxed);
                Accept(moved,repeat);
                Check(repeat,"repeat after hover",pair);
                var changed=Scan(!boxed);
                changed.slots.Single(e=>e.item?.name=="Crude Ammunition").count--;
                Accept(old,changed);
                Check(changed,"changed stack",null,null);
                var incomplete=Scan(!boxed);
                incomplete.lockboxVisible=false;
                Accept(old,incomplete);
                Check(incomplete,"unverified box",null,null);
                void Pending(Product item,int slot)=>app.RememberTitleLoot(
                    new Entry{slot=-1,count=1,item=item,bounds=Roll(slot).bounds},false);
                // A verified, conflicting title at a newly occupied coordinate
                // disproves the assumed order even if the remaining bag matches.
                Pending(pair[boxed?0:1],boxed?3:1);
                var conflict=Scan(!boxed);
                Accept(old,conflict);
                Check(conflict,"contradictory hover",null,null);
                var hole=Scan(!boxed);
                hole.slots.Single(e=>e.slot==(boxed?3:1)).sharedIcon=null;
                Pending(previous.item,2);
                Accept(old,hole);
                Check(hole,"obscured neighbour",(Product)null);
                if(!boxed){
                    var multiple=Scan(true);
                    multiple.slots[3]=Roll(100);
                    Accept(old,multiple);
                    Check(multiple,"different item in box",null,null,null);
                    var reordered=Scan(false);
                    reordered.slots[2]=TestItem("Crude Ammunition",3,8);
                    reordered.slots[3]=Roll(4);
                    Accept(old,reordered);
                    Check(reordered,"middle reorder",null,null);
                }
                if(boxed){
                    old.slots.RemoveAt(3); // Start with an empty box and two adjacent rolls.
                    var lost=Scan(true);
                    lost.slots.Clear();
                    lost.slots.AddRange([Roll(1),TestItem("Crude Ammunition",2,8)]);
                    Pending(pair[0],1); // The other roll may have compacted into slot 1.
                    Accept(old,lost);
                    Check(lost,"drop with stale hover",(Product)null);
                    var separated=Scan(false);
                    separated.slots[0]=old.slots[0];
                    separated.slots[1]=TestItem("Apple Pie",2,1);
                    separated.slots[2].item=pair[1];
                    var kept=Scan(false);
                    kept.slots.Clear();
                    kept.slots.AddRange([Roll(1),TestItem("Apple Pie",2,1),TestItem("Crude Ammunition",3,8)]);
                    Accept(separated,kept);
                    Check(kept,"anchored survivor",pair[0]);
                    // Slot 3 disappeared. The hover on slot 1 is outside the compacted suffix.
                    foreach(bool known in new[]{true,false}){
                        if(!known)separated.slots[0]=Roll(1);
                        var survivor=Scan(true);
                        survivor.slots.Clear();
                        survivor.slots.AddRange([Roll(1),TestItem("Apple Pie",2,1),TestItem("Crude Ammunition",3,8)]);
                        Pending(pair[1],1);
                        Accept(separated,survivor);
                        if(known && survivor.slots[0].item==pair[0])errors.Add("Stale price after conflicting hover");
                        if(!known)Check(survivor,"first hover outside removed suffix",pair[1]);
                    }
                    // Reverse the removal: slot 3 moves over food into slot 2.
                    foreach(int hover in new[]{2,3})
                    foreach(bool known in new[]{false,true}){
                        separated.slots[0]=old.slots[0];
                        separated.slots[2].item=known?pair[1]:null;
                        Pending(pair[0],hover);
                        var shifted=Scan(true);
                        shifted.slots.Clear();
                        shifted.slots.AddRange([TestItem("Apple Pie",1,1),Roll(2),TestItem("Crude Ammunition",3,8)]);
                        app.ResolveSlotNames(separated,shifted,app.pendingTitleLoot,null); // held
                        shifted.slots[1]=Roll(2);
                        Accept(separated,shifted);
                        Check(shifted,"shifted hover "+hover,known?null:pair[0]);
                        if(app.pendingTitleLoot!=null)throw new Exception("Shifted hint not consumed");
                    }
                    // Dropping the first roll moves two verified rolls over one
                    // another. A hover at their shared coordinate cannot retitle either.
                    foreach(var hover in pair){
                        var before=Scan(false);
                        before.slots.Clear();
                        before.slots.AddRange([Roll(1),TestItem("Apple Pie",2,1),Roll(3),Roll(4),TestItem("Crude Ammunition",5,8)]);
                        before.slots[2].item=pair[0];
                        before.slots[3].item=pair[1];
                        var after=Scan(false);
                        Pending(hover,3);
                        Accept(before,after);
                        Check(after,"two rolls share a hover coordinate",pair);
                        if(app.pendingTitleLoot!=null)throw new Exception("Stale hover after compaction");
                    }
                    var withBox=Scan(true);
                    withBox.slots.Clear();
                    withBox.slots.AddRange([old.slots[0],TestItem("Crude Ammunition",2,8),Roll(100)]);
                    withBox.slots[2].item=pair[1];
                    var added=Scan(true);
                    added.slots[3]=Roll(100);
                    added.slots[3].item=pair[1]; // A confirmed box cannot identify either bag roll.
                    Accept(withBox,added);
                    Check(added,"insertion beside same-art box",null,null,pair[1]);
                    var more=Scan(true);
                    more.slots.Clear();
                    more.slots.AddRange([Roll(1),Roll(2),Roll(3),TestItem("Crude Ammunition",4,8)]);
                    Accept(old,more);
                    Check(more,"ambiguous insertion",null,null,null);
                    var ambiguous=Scan(true);
                    ambiguous.slots.Clear();
                    ambiguous.slots.AddRange([Roll(1),TestItem("Crude Ammunition",2,8),Roll(100)]);
                    Accept(old,ambiguous);
                    Check(ambiguous,"ambiguous deposit",null,null);
                }
                app.RememberTitleLoot(new Entry{slot=-1,count=1,item=pair[0],bounds=Roll(boxed?2:1).bounds},false);
                app.reported=true;
                app.ResetRun();
                app.CheckReading("new raid",true,0,0,Array.Empty<Entry>());
                var fresh=Scan(!boxed);
                Accept(data,fresh);
                Check(fresh,"reset",null,null);
            }
        }
        if(errors.Count!=0)throw new Exception(string.Join(", ",errors));
        Console.WriteLine("PASS shared recipes and missive variants, lockbox compaction, changed anchors, ambiguity and reset");
    }

    // Synthetic accepted readings. No player screenshots, paths or account data.
    // A cached title has been verified outside the hidden lockbox. Its later
    // disappearance from the bag is not evidence that it went back into the box.
    static void CheckHiddenTitle(){
        using var app=new Loot();
        app.showGain.Checked=false;
        app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
        var title=TestItem("Gunsmith Recipe - Longboy",100,1).item;
        var family=sharedArt[title];
        Reading Read(bool full,int slot=0,Product inspect=null){
            var r=new Reading{valid=true,full=full,capacity=21,lockboxVisible=full,slingVisible=full};
            r.slots.Add(TestItem("Journeyman Tongs",1,1));
            if(slot!=0){
                var bounds=slot==100?new Rectangle(107,896,106,106):new Rectangle(1228,731,106,106);
                r.slots.Add(new Entry{slot=slot,count=1,bounds=bounds,sharedIcon=family});
                if(inspect!=null)app.RememberTitleLoot(new Entry{slot=-1,count=1,bounds=bounds,item=inspect},false);
            }
            if(app.ResolveSlotNames(data,r,app.pendingTitleLoot,null))app.pendingTitleLoot=null;
            app.Sections(r);
            return data=r;
        }
        Product Box(Reading r)=>r.slots.Find(e=>e.slot==100)?.item;
        if(Box(Read(true,100,title))!=title || Box(Read(false))!=title)
            throw new Exception("Uncontested hidden title lost");
        var other=TestItem("Metallurgist Recipe - Club",2,1).item;
        if(sharedArt[other]!=family || Box(Read(false,2,other))!=title || Box(Read(false))!=title ||
           Box(Read(true,100))!=title)throw new Exception("Different recipe displaced the verified title");
        Read(false);
        var outside=Read(false,2,title);
        if(!outside.ambiguous || Box(outside)!=null || outside.slots.Single(e=>e.slot==2).item!=title)
            throw new Exception("Expected a verified withdrawal candidate");
        var run=new Expedition{result="Died",value=1764};
        run.finds.Add(new FindValue{name=title.name,quantity=1,value=title.price});
        var missing=Read(false);
        var reopened=Read(true,100);
        long? Kept(Reading r)=>ProtectedValue(r,app.start,run);
        Console.WriteLine($"Contested lockbox: hidden={Kept(missing)?.ToString()??"?"}, reopened={Kept(reopened)?.ToString()??"?"}");
        if(Box(missing)!=null || Box(reopened)!=null || Kept(missing)!=null || Kept(reopened)!=null)
            throw new Exception("Reused contested lockbox title");
        if(Box(Read(true,100,title))!=title)throw new Exception("Fresh tooltip discarded");
    }

    static void CheckBoxMove(){
        CheckHiddenTitle();
        CheckTitleShift();
        using var app=new Loot();
        app.showGain.Checked=false;
        app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
        var other=new Product{name="Other loot",price=10643,max=1};
        var stack=new Product{name="Stack",price=141,max=10};
        var sling=new Product{name="Sling item",price=296,max=1};
        var recipe=products.Single(p=>p.name=="Metallurgist Recipe - Longsword");
        Entry Slot(int slot,Product item,bool named=false)=>new(){
            slot=slot,count=1,item=named?item:null,sharedIcon=sharedArt[item],
            bounds=new Rectangle(slot==100?107:667,slot==100?896:224,106,106)};
        void Read(params Entry[] entries){
            var old=data;
            data=new Reading{valid=true,full=true,capacity=21,lockboxVisible=true,slingVisible=true,coins=new[]{0,0,70}};
            data.slots.Add(new Entry{slot=1,count=1,item=other});
            data.slots.Add(new Entry{slot=entries.Any(e=>e.slot==6)?7:6,count=4,item=stack});
            data.slots.Add(new Entry{slot=101,count=1,item=sling});
            data.slots.AddRange(entries);
            app.ResolveSlotNames(old,data,null,null);
            app.Sections(data);
            app.origin="AUTO";
            app.Display("Test");
        }
        // A plausible but unrelated sprite must not replace the only known
        // title on the first frame. A persistent change is a real replacement.
        Reading Frame(params Entry[] slots){
            var r=new Reading{valid=true,full=true,capacity=21,lockboxVisible=true,slingVisible=true};
            r.slots.AddRange(slots);
            return r;
        }
        foreach(var named in new[]{recipe,products.Single(p=>p.name=="Grotesquerie - Cherub"),
                                   products.Single(p=>p.name=="Noble - Halberd")}){
            foreach(int position in new[]{6,100}){
                var old=Frame(Slot(position,named,true));
                var wrong=Frame(new Entry{slot=position,item=other,count=1});
                if(!app.RetryTitleReplacement(old,wrong) || app.RetryTitleReplacement(old,wrong))
                    throw new Exception("Replacement must defer exactly once");
                if(app.RetryTitleReplacement(old,Frame()) ||
                   app.RetryTitleReplacement(old,Frame(Slot(position,named,true))) ||
                   app.RetryTitleReplacement(old,Frame(Slot(position,recipe,true))))
                    throw new Exception("Unexpected retry for drop or real verified title");
                if(!app.RetryTitleReplacement(old,wrong) ||
                    app.RetryTitleReplacement(old,Frame(Slot(position,named,true))))
                    throw new Exception("Returning identity was delayed");
            }
        }
        var known=Frame(Slot(6,recipe,true));
        var obscured=Frame(new Entry{slot=6,item=other,count=1});
        var slingGhost=Frame(Slot(6,recipe,true),new Entry{slot=101,item=other,count=1});
        var emptyIcon=Frame(Slot(6,recipe,true),new Entry{slot=100,count=1});
        var matching=Frame(Slot(6,recipe,true),Slot(100,recipe));
        app.ForgetBoxMove();
        if(app.RetryTitleReplacement(known,slingGhost) || !app.RetryTitleReplacement(known,obscured))
            throw new Exception("Conflict requires a previous titled slot");
        long deadline=app.replacementUntil;
        if(!app.RetryTitleReplacement(known,slingGhost) || !app.RetryTitleReplacement(known,emptyIcon) ||
            app.replacementUntil!=deadline || app.RetryTitleReplacement(known,matching))
            throw new Exception("Drag must defer only unproven extra storage icons");
        app.replacementUntil=Environment.TickCount64-1;
        if(app.RetryTitleReplacement(known,slingGhost))throw new Exception("Expired drag delayed a real addition");
        app.ForgetBoxMove();
        // A dragged stack can cover a named recipe rather than an empty bag slot.
        var boxedStack=new Entry{slot=100,item=stack,count=3,bounds=new Rectangle(107,896,106,106)};
        var dragging=Frame(Slot(6,recipe,true),boxedStack);
        var covered=Frame(new Entry{slot=6,item=other,count=1},boxedStack);
        app.BeginBoxDrag(dragging,boxedStack.bounds,stack,Environment.TickCount64);
        if(!app.RetryTitleReplacement(dragging,covered) || app.RetryTitleReplacement(dragging,covered))
            throw new Exception("Lockbox withdrawal bypassed the recipe check");
        app.ForgetBoxMove();
        var original=Frame(Slot(6,recipe,true),new Entry{slot=7,item=other,count=1});
        var swapped=Frame(new Entry{slot=6,item=other,count=1},Slot(7,recipe,true));
        if(app.RetryTitleReplacement(original,swapped))throw new Exception("Two-slot swap delayed");
        Console.WriteLine("PASS bounded identity retry, persistent replacement, removal, recovery and swap");
        Read(Slot(6,recipe,true));
        if(app.loot!=16823)throw new Exception("Invalid fixture");
        // Accepted frames were 1381, 249 and 250 ms apart during a drag.
        System.Threading.Thread.Sleep(1381);
        Read(Slot(6,recipe),Slot(100,recipe));
        if(app.loot!=16823 || data.slots.Last().item!=null)throw new Exception("Overlap double counted");
        System.Threading.Thread.Sleep(249);
        Read();
        if(app.loot!=11573)throw new Exception("Empty reading created phantom loot");
        System.Threading.Thread.Sleep(250);
        Read(Slot(100,recipe));
        if(app.loot!=16823 || app.missing!=0 || data.provisional || data.slots.Last().item!=recipe)
            throw new Exception($"Lost named transfer after overlap and gap: {app.loot}c");
        var run=new Expedition{result="Died",value=app.loot,pouch=ReportCalculations.Gain(app.cash,app.initialCash)};
        run.finds.AddRange(app.netFinds.Values);
        var kept=ProtectedValue(data,app.start,run);
        if(run.finds.Sum(f=>f.value)!=16753 || run.pouch!=70 || kept!=5250 || run.value-kept!=11573)
            throw new Exception("Incorrect death split");
        Console.WriteLine("PASS 16753 items + 70 coins = 16823, protected 5250, outside 11573");
        void Unknown(){
            if(data.slots.Last().item!=null || app.missing==0 || ProtectedValue(data,app.start,run)!=null)
                throw new Exception("Priced an unproven move");
        }
        var missive=products.Single(p=>p.name=="Grotesquerie - Cherub");
        foreach(var item in new[]{recipe,missive,products.Single(p=>p.name=="Noble - Halberd")}){
            Read();
            Read(Slot(6,item,true));
            Read(Slot(6,item),Slot(100,item));
            Read();
            Read(Slot(100,item));
            Read(Slot(100,item));
            if(data.slots.Last().item!=item || app.loot!=11573+item.price || app.missing!=0)
                throw new Exception("Missing deposit "+item.name);
            Read(Slot(3,item),Slot(100,item));
            if(app.loot!=11573+item.price)throw new Exception("Reverse overlap");
            Read();
            Read(Slot(3,item));
            if(data.slots.Last().item!=item || app.loot!=11573+item.price ||
               ProtectedValue(data,app.start,run)!=0)throw new Exception("Missing withdrawal");
            Read(Slot(100,item));
            if(data.slots.Last().item!=item)throw new Exception("Direct transfer");
        }
        Read();
        Read(Slot(6,recipe,true));
        Read();
        Read(Slot(100,recipe)); // Drop, no overlap before a later appearance.
        Unknown();
        Read(Slot(6,recipe,true),Slot(8,recipe,true));
        Read(Slot(100,recipe));
        Unknown();
        Read(Slot(6,recipe,true));
        Read(Slot(100,missive));
        Unknown();
        Read(Slot(6,recipe,true));
        Read(new Entry{slot=100,count=1});
        Unknown();
        Read(Slot(6,recipe,true));
        Read(Slot(6,recipe),Slot(100,recipe));
        System.Threading.Thread.Sleep(1300);
        Read();
        Read(Slot(100,recipe));
        Unknown();
        Read(Slot(6,recipe,true));
        Read(Slot(6,recipe),Slot(100,recipe));
        Read();
        app.reported=true;
        app.ResetRun();
        app.CheckReading("next",true,0,0,Array.Empty<Entry>());
        Read(Slot(100,recipe));
        Unknown();
        Console.WriteLine("PASS recipe, Missive, schematic, reverse, drop, duplicates, unknown, expiry and reset");
        app.reported=true;
        app.ResetRun();
        app.CheckLongboyMove();
    }

    // Reproduce the accepted bag, lockbox and sling readings around a drag and
    // two trips through a container. No hover hints after the initial title.
    void CheckLongboyMove(){
        var title=products.Single(p=>p.name=="Gunsmith Recipe - Longboy");
        var gear=new[]{TestItem("Brown Betty",0,1),TestItem("Pricker",1,1),
            TestItem("Sealed Bloodbag",2,1),TestItem("Silver Pocket",9,1)};
        CheckReading("before pickup",true,29,0,new[]{TestItem("Linseed Oil",1,3),
            TestItem("Crude Ammunition",2,8),TestItem("Crude Ampoule",3,2)},gear);
        Entry Recipe(int slot,bool named=false)=>new(){slot=slot,count=1,item=named?title:null,
            sharedIcon=sharedArt[title],bounds=slot==100?new(107,672,106,106):new(219,224,106,106)};
        Reading Scan(Entry bag=null,Entry box=null,bool full=true){
            var r=new Reading{valid=true,full=full,capacity=5,lockboxVisible=full,slingVisible=full,coins=new[]{0,0,29}};
            r.equipped.AddRange(gear);
            r.slots.Add(TestItem("Blacksmith's Tongs",1,1));
            if(bag!=null)r.slots.Add(bag);
            int i=r.slots.Count;
            r.slots.Add(TestItem("Linseed Oil",++i,3));
            r.slots.Add(TestItem("Crude Ammunition",++i,22));
            r.slots.Add(TestItem("Crude Ampoule",++i,2));
            if(box!=null)r.slots.Add(box);
            if(full)r.slots.Add(new Entry{slot=101,count=1,bounds=new(107,448,218,106)});
            return r;
        }
        long AcceptScan(Reading next){
            var prior=data;
            data=next;
            ResolveSlotNames(prior,next,null,null);
            Sections(next);
            origin="AUTO";
            Display("Longboy");
            return loot;
        }
        bool Named(int slot)=>data.slots.Single(e=>e.slot==slot).item==title &&
            data.slots.Count(e=>e.item==title)==1;
        if(AcceptScan(Scan(Recipe(2,true)))!=1686)throw new Exception("Invalid Longboy fixture");
        Reading Overlap()=>Scan(Recipe(2,true),new Entry{slot=100,count=-1,bounds=new(107,672,106,106)});
        for(int i=0;i<3;i++){
            if(AcceptScan(Overlap())!=1686 || !Named(2))throw new Exception("Drag double counted");
        }
        long moved=AcceptScan(Scan(box:Recipe(100)));
        bool deposit=Named(100);
        AcceptScan(Scan(box:Recipe(100,true))); // independent confirmed lockbox title
        for(int i=0;i<3;i++)
            if(AcceptScan(Scan(full:false))!=1686 || !data.cachedBox || !Named(100))
                throw new Exception("Hidden box lost value");
        long reopened=AcceptScan(Scan(box:Recipe(100)));
        Console.WriteLine($"Longboy: drag={moved}c, reopened={reopened}c, expected 1686c each");
        if(!deposit || moved!=1686 || reopened!=1686 || !Named(100) || missing!=1)
            throw new Exception("Lost Longboy or priced unknown sling");
        AcceptScan(Scan(full:false));
        if(AcceptScan(Scan(box:Recipe(100)))!=1686 || !Named(100) ||
           AcceptScan(Scan(Recipe(2)))!=1686 || !Named(2))throw new Exception("Reopen or withdrawal lost title");
        Console.WriteLine("PASS Longboy through unreadable overlap, bag compaction, repeated containers and withdrawal");

        // Check the actual timing independently of test-machine speed. The
        // blank count during overlap must not extend the transfer window.
        bool Transfer(int elapsed,Action<Reading> change=null){
            ForgetBoxMove();
            FollowBoxMove(Scan(Recipe(2,true)),0);
            foreach(int delay in new[]{639,779,909})FollowBoxMove(Overlap(),delay);
            var dest=Scan(box:Recipe(100));
            change?.Invoke(dest);
            FollowBoxMove(dest,elapsed);
            return dest.slots.Single(e=>e.slot==100).item!=null;
        }
        if(!Transfer(1031) || Transfer(BoxMoveWindowMs+1) ||
           Transfer(1031,r=>r.slots.Last().slot=102) || Transfer(1031,r=>r.slots.Last().bounds=Rectangle.Empty) ||
           Transfer(1031,r=>r.slots[2].count--) || Transfer(1031,r=>r.equipped.RemoveAt(0)) ||
           Transfer(1031,r=>r.slots[1].item=null))
            throw new Exception("Unsafe transfer timing, weapon, stack, gear or unknown bag slot");

        void Hide(){
            AcceptScan(Scan(box:Recipe(100,true)));
            AcceptScan(Scan(full:false));
        }
        void Reject(Reading next){
            AcceptScan(next);
            if(data.slots.Single(e=>e.slot==100).item!=null || loot!=176)
                throw new Exception("Reused a stale or ambiguous lockbox title");
        }
        Hide();
        if(AcceptScan(Scan())!=176)throw new Exception("Kept dropped recipe");
        Reject(Scan(box:Recipe(100)));
        Hide();
        Reject(Scan(Recipe(2),Recipe(100)));
        Hide();
        var different=Recipe(100);
        different.sharedIcon=sharedArt[products.Single(p=>p.name=="Grotesquerie - Cherub")];
        Reject(Scan(box:different));
        Hide();
        data.ambiguous=true;
        Reject(Scan(box:Recipe(100)));
        Hide();
        var otherRecipe=Recipe(100);
        var confirmed=products.Single(p=>p.name=="Metallurgist Recipe - Longsword");
        otherRecipe.item=confirmed;
        if(AcceptScan(Scan(box:otherRecipe))!=176+confirmed.price || !data.slots.Any(e=>e.item==confirmed))
            throw new Exception("Overwrote a different confirmed recipe");
        Console.WriteLine("PASS recorded drag timing, expiry, weapon, gear, stack, drop, duplicate, different and ambiguous titles");

        // The last container and Tab views of the run had a different bag,
        // a moved weapon and an unreadable toolbelt slot. Only the plate is new.
        Reading LastView(bool full){
            var r=Scan(TestItem("Indigo Flakes",2,4),full?Recipe(100):null,full);
            r.slots[3].count=21;
            r.slots[4].count=4;
            r.coins=new[]{0,3,58};
            r.equipped.RemoveAt(1);
            r.unreadGear=1<<1;
            if(full){
                r.slots.Last().item=gear[1].item;
                r.equipped.Add(TestItem("Steel Armour Plate",3,1));
            }
            return r;
        }
        var known=Scan(box:Recipe(100,true));
        known.slots.Last().item=gear[1].item;
        known.equipped.RemoveAt(1);
        AcceptScan(known);
        long hidden=AcceptScan(LastView(false));
        long final=AcceptScan(LastView(true));
        if(hidden!=2312 || final!=8869 || !Named(100))
            throw new Exception($"Final partial inventory lost title: {hidden} -> {final}");
        Console.WriteLine("PASS partial toolbelt, changed loot and plate pickup 2312 + 6557 = 8869c");
    }
}
