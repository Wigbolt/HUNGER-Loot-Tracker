// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.IO;

partial class Loot {
    // The second input is a crop of the same stash while hovering slot 13.
    internal static void CheckWeaponReview(string full,string hover){
        Init();
        using var source=new Bitmap(full);
        using var page=source.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var scan=new StorageScan(weapons:true);
        for(int pass=0;pass<2;pass++){
            var frame=scan.Analyze(page,false);
            if(frame?.Read.Count!=25 || frame.Read[13]!=new Stock("Zweihander",1,38000) ||
               scan.Merge(frame)!=(pass==1))throw new Exception("Weapon recognition or confirmation failed");
        }
        if(scan.Current.Slots.Count!=25 || scan.Current.Cached.Count!=0)
            throw new Exception("Incomplete weapons page");
        var slot=new Rectangle(515,499,218,106);
        using var crop=new Bitmap(hover);
        using(var g=Graphics.FromImage(page))g.DrawImageUnscaled(crop,474,5);
        var hovered=scan.Analyze(page,false);
        if(hovered?.Read.GetValueOrDefault(13)?.Name!="Zweihander")
            throw new Exception("Hover lost the Zweihander");
        Entry Title(string name,int dx=0)=>new Entry{item=products.First(p=>p.name==name),count=1,
            slot=-1,bounds=new Rectangle(slot.X+dx,slot.Y,slot.Width,slot.Height)};
        var conflict=scan.Analyze(page,false,Title("Rapier"));
        if(conflict==null || conflict.Read.ContainsKey(13) || conflict.Titled!=0)
            throw new Exception("Gold badge overrode a conflicting weapon title");
        // Remove the rarity mark to isolate the title path.
        using(var g=Graphics.FromImage(page))g.FillRectangle(Brushes.Black,slot.X+10,slot.Y+8,15,20);
        foreach(var title in new[]{null,Title("Rapier"),Title("Zweihander",224)}){
            var missed=scan.Analyze(page,false,title);
            if(missed==null || missed.Read.ContainsKey(13) || missed.Titled!=0)
                throw new Exception("Unverified weapon accepted");
        }
        var matched=scan.Analyze(page,false,Title("Zweihander"));
        if(matched?.Titled!=13 || matched.Read[13].Name!="Zweihander")
            throw new Exception("Matching weapon title was ignored");
        Console.WriteLine("PASS 25 weapons, hover, missing rarity, wrong title, adjacent title and matching title");
    }

    // A native screenshot can be clipped at the right/bottom. Replay the original grid twice.
    public static int CheckStoragePage(string path,string expected,int? lastSlot){
        Init();
        CheckStorageQuestSlots();
        using var image=new Bitmap(path);
        using var page=image.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        int width=StashWidth(page,50,201);
        var scan=new StorageScan(weapons:width==218);
        Console.WriteLine($"Badge {StorageBadge.Read(page)}, slot width {width}");
        for(int pass=0;pass<2;pass++){
            var frame=scan.Analyze(page,false)??throw new Exception(scan.Blocked);
            if(scan.Merge(frame)!=(pass==1))throw new Exception("Expected two matching pages");
            var slots=StorageQuestSlots(scan,frame,0,1).ToArray();
            if(slots.Length!=(pass==0?0:frame.Read.Count) ||
                slots.Any(s=>s.Bounds.Width!=width || !StorageScan.StorageRims(page,s.Bounds.X,s.Bounds.Y)))
                throw new Exception("Expected confirmed stash markers at visible rims only");
        }
        if(width==106 && scan.Current.Used==227 && scan.Current.Capacity==255)
            CheckStorageTooltip(scan,page);
        var s=scan.Current;
        if(s.Slots.Count==0)throw new Exception("Expected a populated page");
        Console.WriteLine($"{scan.CapacitySource} {s.Used}/{s.Capacity}, {s.Slots.Count} valued, slots {s.Slots.Keys.Min()}..{s.Slots.Keys.Max()}");
        return $"{s.Used}/{s.Capacity}"==expected && s.Missing>=0 && scan.CapacitySource=="digits" &&
            (lastSlot==null || s.Slots.Keys.Max()==lastSlot)?0:1;
    }

    // Read the original pixels. A clipped right/bottom edge must not rescale the badge.
    public static int CheckNativeStorage(string path){
        Init();
        using var image=new Bitmap(path);
        using var page=image.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var digits=StorageBadge.Read(page);
        Console.WriteLine($"Storage badge {digits}, selected tab {StashWidth(page,50,201)}");
        if(digits!=(287,328))throw new Exception("Native storage digits");
        // Scale the display first, then crop on the same pixel boundaries as CaptureRegion.
        foreach(var size in new Size[]{new(1920,1080),new(1920,1200),new(1867,1050),new(2560,1080)}){
            float ratio=DisplayScale(size);
            int origin=ViewLeft(size,ratio);
            using var screen=new Bitmap(size.Width,size.Height);
            using(var g=Graphics.FromImage(screen))Resample(g,image,new(origin,0,image.Width*ratio,image.Height*ratio));
            using var small=screen.Clone(PhysicalBounds(new(0,0,1210,250),ratio,new(origin,0)),page.PixelFormat);
            using var normalized=new Bitmap(1210,250){Tag=size};
            using(var g=Graphics.FromImage(normalized))
                Resample(g,small,new(0,0,small.Width/ratio,small.Height/ratio));
            if(StorageBadge.Read(normalized)!=(287,328))throw new Exception("Scaled storage digits "+size);
        }
        using(var tabs=page.Clone(PanelRecognition.Stash,page.PixelFormat))
            if(RecoveryTab(tabs)!=106 || Header(image,88,168) || Header(image,1098,674) || PouchAnchor(image,1314,139))
                throw new Exception("Expected a distinct stash, no inventory, loot grid or pouch");
        CheckStashRecovery(page);
        CheckCoveredReorder();
        var scan=new StorageScan();
        for(int pass=0;pass<2;pass++){
            var frame=scan.Analyze(page,false)??throw new Exception(scan.Blocked);
            if(scan.CapacitySource!="digits" || scan.Merge(frame)!=(pass==1))
                throw new Exception("Expected two matching pages without OCR");
        }
        var s=scan.Current;
        if(s.Used!=287 || s.Capacity!=328 || s.Slots.Count!=90)throw new Exception("Missing first page");
        Console.WriteLine($"PASS storage page {s.Slots.Count} slots, {s.Used}/{s.Capacity}, {scan.CapacitySource}");
        return 0;
    }

    // Native 2560x1440 weapon tab, with the fifth slot highlighted. Keep the capture private.
    public static int WeaponSabres(string file){
        Init();
        using var image=new Bitmap(file);
        using var crop=image.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var scan=new StorageScan(weapons:true);
        for(int pass=0;pass<3;pass++){
            var frame=scan.Analyze(crop,false)??throw new Exception(scan.Blocked);
            scan.Merge(frame);
            if(pass==0 && scan.Current.Slots.Count!=0)throw new Exception("Unconfirmed weapon");
            if(pass==0)continue;
            var s=scan.Current;
            Console.WriteLine($"Weapons {s.Slots.Count}/{s.Used}, value {s.Vendor}, unread {string.Join(",",frame.Unread.Keys)}");
            if(!s.Complete || s.Used!=23 || s.Capacity!=30 || s.Slots.Count!=23 || s.Vendor!=50656 ||
                frame.Unread.Count!=0 || s.Slots.Any(p=>p.Value.Units!=1) ||
                Enumerable.Range(3,5).Any(id=>s.Slots[id]!=new Stock("Sabre",1,3800)))
                throw new Exception("Five individual Sabres, including hover");
        }
        Entry Read(int y){
            const int x=515;
            var features=IconFeatures(crop,x,y,true);
            return ReadHubItem(crop,x,y,new(x,y,218,106),-1,null,y,default,true,features,Batch.Evaluate(features));
        }
        if(Read(277)!=null)throw new Exception("Misaligned weapon given a price");
        using(var g=Graphics.FromImage(crop))g.FillRectangle(Brushes.Black,522,280,24,24);
        if(Read(275)!=null)throw new Exception("Ambiguous blade accepted with rarity covered");
        return 0;
    }

    // Private videos stay outside the source tree. Read ordered, full-size frames.
    public static int WeaponFrame(string file){
        Init();
        using var image=new Bitmap(file);
        using var crop=image.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        if(new StorageScan().Analyze(crop,false)!=null)throw new Exception("General accepted a weapon tab");
        var scan=new StorageScan(weapons:true);
        for(int i=0;i<2;i++){
            var frame=scan.Analyze(crop,false);
            Console.WriteLine($"tab={StashWidth(crop,50,201)} source={scan.CapacitySource} blocked={scan.Blocked} used={frame?.Used}/{frame?.Capacity} count={frame?.Read.Count} unread={frame?.Unread.Count}");
            if(frame==null)return 1;
            if(scan.Merge(frame)!=(i==1))throw new Exception("Two-frame confirmation");
        }
        foreach(var group in scan.Current.Slots.GroupBy(p=>p.Value))
            Console.WriteLine($"{group.Key} slots={string.Join(",",group.Select(p=>p.Key))}");
        var weapons=scan.Current;
        Console.WriteLine($"Total {weapons.Vendor}");
        if(!weapons.Complete || weapons.Vendor!=28776 || weapons.Slots.Count!=30 ||
            weapons.Slots.Any(p=>p.Value.Units!=1 || p.Value.Name!=(p.Key==1?"Morgan":p.Key<=12?"Deux":p.Key<=25?"Spear":"Longsword")))
            throw new Exception("Weapon counts or value");
        using var v=new PreviewLauncher();
        SampleStash(v);
        var prior=v.storage;
        v.stashVisible=true;
        v.storageGeneral=false;
        v.RecordStorage(weapons,true);
        v.hubPerf.Drain();
        if(v.storage!=prior || Storage.LoadWeapons().Vendor!=28776 || v.weaponStorage.History.Count!=1)
            throw new Exception("Weapon data mixed into general storage");
        string dir=Path.Combine(AppContext.BaseDirectory,"..","screens");
        Directory.CreateDirectory(dir);
        foreach(int width in new[]{960,1600}){
            using var panel=new TradePanel(v,null,true,true){Size=new(width,width*9/16)};
            panel.CheckWeaponPanel(dir);
        }
        CheckStorage();
        Console.WriteLine("PASS 30 weapon slots, ammo excluded, independent storage, history, F8 and tab switching");
        return 0;
    }
    public static int StorageFrames(string folder){
        Init();
        var scan=new StorageScan();
        int general=0,accepted=0,native=0;
        // Benchmark only scan and reconciliation. Hash the output outside that interval.
        bool profile=Environment.GetEnvironmentVariable("HB_STASH_PROFILE")=="1";
        if(profile)FixtureInput.GuardBenchmark();
        void Observe(Bitmap pixels,bool tall){
            general++;
            long before=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
            var frame=scan.Analyze(pixels,tall);
            if(frame!=null){
                if(scan.CapacitySource=="digits")native++;
                accepted++;
                scan.Merge(frame);
                scan.Markers(frame);
            }
            if(!profile)return;
            double ms=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            var snapshot=new {frame,scan.Blocked,scan.CapacitySource,scan.Current.Slots,scan.Current.Used,scan.Current.Capacity,scan.Current.Cached,scan.Unresolved};
            var json=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(snapshot);
            var digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(json));
            Console.WriteLine(FormattableString.Invariant($"SCAN,{general},{ms:F6},{bytes},{digest}"));
        }
        using var wide=new WideFrame(new Size(5120,1440),CaptureMode.Hub);
        foreach(var file in Directory.GetFiles(folder,"*.png").OrderBy(x=>x)){
            using var image=new Bitmap(file);
            if(image.Height==1440 && image.Width is 1100 or 2304){
                var display=new Size(2304,1440);
                float scale=DisplayScale(display);
                using var tile=image.Clone(PhysicalBounds(new(0,0,1210,1440),scale,Point.Empty),System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                using var normalized=new Bitmap(1210,1440){Tag=display};
                using(var canvas=Graphics.FromImage(normalized))
                    Resample(canvas,tile,new RectangleF(0,0,tile.Width/scale,tile.Height/scale));
                if(StashWidth(normalized,50,201)!=106)continue;
                Observe(normalized,true);
                continue;
            }
            if(image.Height!=1440 || image.Width is not (2560 or 5120))throw new Exception("Expected native 1440p frames");
            int left=ViewLeft(image.Size,1);
            using var crop=new Bitmap(NativeStash.Width,NativeStash.Height);
            var source=new Rectangle(left,0,crop.Width,crop.Height);
            using(var g=Graphics.FromImage(crop)){
                if(image.Width==5120){
                    wide.Select(CaptureMode.Hub);
                    if(wide.StashReady(NativeStash))throw new Exception("Stale coverage");
                    var plan=wide.NextPlan(CaptureMode.Hub,true);
                    using(var staged=Graphics.FromImage(wide.Image))
                        staged.DrawImage(image,source,source,GraphicsUnit.Pixel);
                    wide.Select(CaptureMode.Hub,plan);
                    if(!wide.StashReady(NativeStash) || !wide.Copy(g,source,0,0))
                        throw new Exception("Missing DXGI crop");
                }else g.DrawImageUnscaled(image,0,0);
            }
            if(StashWidth(crop,50,201)!=106){scan=new StorageScan();continue;}
            Observe(crop,false);
        }
        var result=scan.Current;
        Console.WriteLine($"General={general} accepted={accepted} digits={native} header={result.Used}/{result.Capacity} valued={result.Slots.Count} missing={result.Missing}");
        return result.Capacity>0 && result.Slots.Count>0 && result.Missing>=0?0:1;
    }
    static void CheckStashKey(Loot app,string file){
        using var raw=new Bitmap(file);
        using var wide=new WideFrame(raw.Size,CaptureMode.Hub);
        wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,raw.Size)});
        using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(raw,0,0);
        var old=(scale,viewLeft,inventorySpan,gridOffset,app.preparedDisplay,app.wideFrame);
        try{
            (scale,viewLeft,inventorySpan,gridOffset)=(DisplayScale(raw.Size),0,0,Point.Empty);
            app.preparedDisplay=raw.Size;
            app.wideFrame=wide;
            Bitmap Grab(Rectangle r){
                var b=new Bitmap(r.Width,r.Height){Tag=raw.Size};
                using var g=Graphics.FromImage(b);
                app.CaptureRegion(g,r.X,r.Y,r.Width,r.Height,true,true,extended:true);
                return b;
            }
            var p=new Point(904,552);
            var crop=StashCrop(p,106);
            using var tile=Grab(crop);
            byte[] Title(Rectangle slot){
                using var line=Grab(TitleRegion(slot));
                return TitleInk(line);
            }
            var first=StashRead(tile,crop,p,null,app,Title);
            app.titleWork?.GetAwaiter().GetResult();
            var key=StashRead(tile,crop,p,first,app,Title);
            if(key is not {slot:-1,count:1,item.name:"The Pit Key"})
                throw new Exception("Stash key title or uses counted as units: "+key?.item.name);
            // The tooltip covers the scrollbar. Only the hovered slot may be added.
            var prior=new Storage{Used=226,Capacity=255,Slots=new(){
                [14]=new("Gold Key",5,2560),[15]=new("Gold Key",2,2560),
                [25]=new("Powder Cake",2,500),[26]=new("Steel Armour Plate",1,6557),
                [33]=new("Ambergris",3,186),[34]=new("Blacksmith's Tongs",3,134)}};
            var scan=new StorageScan{Current=prior};
            using var image=Grab(new Rectangle(0,0,1210,276+StorageViewport(raw.Size)));
            for(int i=0;i<3;i++){
                var page=scan.Analyze(image,false,key);
                if(page?.Titled!=28 || scan.Merge(page)!=(i==1))
                    throw new Exception("Stash key confirmation "+i);
            }
            if(scan.Current.Slots[28]!=new Stock("The Pit Key",1,8152) ||
               scan.Current.Vendor!=prior.Vendor+8152 || scan.Current.Slots.ContainsKey(27))
                throw new Exception("Stash key duplicate, price or neighbour");
            Console.WriteLine("PASS 2304x1440 The Pit Key, covered scrollbar, 1 key, 3 uses, no duplicate");
        }finally{
            (scale,viewLeft,inventorySpan,gridOffset,app.preparedDisplay,app.wideFrame)=old;
        }
    }
    static void CheckCoveredReorder(){
        const int price=74;
        // A covered stack can explain an isolated quantity change, but cannot
        // explain two other confirmed replacements or two newly occupied slots.
        foreach(bool displaced in new[]{false,true}){
            var scan=new StorageScan();
            var ten=new Stock("Bandage",10,price);
            var five=ten with {Units=5};
            var initial=new Shelf(5,80,new(){[1]=ten,[2]=five,[3]=new("A",1,10),[4]=new("B",1,20),[5]=new("C",1,30)});
            scan.Merge(initial);scan.Merge(initial);
            var saved=scan.Current;
            var hidden=new Shelf(5,80,new(){[1]=five,[3]=initial.Read[3],[4]=initial.Read[4],[5]=initial.Read[5]});
            hidden.Unread[2]=new(179,275);
            if(scan.Merge(hidden) || scan.Merge(hidden) || !scan.Verifying || scan.Current!=saved)
                throw new Exception("Isolated hidden swap must wait");
            var moved=new Shelf(5,80,new(){[1]=five,[displaced?6:3]=initial.Read[4],
                [displaced?7:4]=initial.Read[3],[5]=initial.Read[5]});
            moved.Unread[2]=hidden.Unread[2];
            bool first=scan.Merge(moved);
            var early=scan.Markers(moved);
            bool held=!first && scan.Verifying && scan.Current==saved && early.Length==0;
            bool accepted=scan.Merge(moved);
            var markers=scan.Markers(moved);
            bool ok=held && accepted && !scan.Verifying && scan.ReviewReady && markers.SequenceEqual([hidden.Unread[2]]) &&
                scan.ResetReason==(displaced?"displaced slots":"multiple replacements") &&
                scan.Current.Missing==1 && !scan.Current.Slots.ContainsKey(2) &&
                scan.Current.Vendor==5*price+60 && moved.Read.All(p=>scan.Current.Slots.GetValueOrDefault(p.Key)==p.Value);
            var clear=new Shelf(5,80,new(moved.Read){[2]=ten});
            ok&=!scan.Merge(clear) && scan.Merge(clear) && scan.Current.Complete &&
                scan.Current.Vendor==15*price+60 && scan.Current.Slots[2]==ten && saved.Slots[1]==ten;
            if(!ok)throw new Exception($"Covered reorder displaced={displaced}, held={held}, reset={accepted}, markers={markers.Length}");
        }
        Console.WriteLine("PASS hidden swaps held, confirmed replacements and displacements release markers");
    }

    static void CheckStorage(){
        CheckStorageQuestSlots();
        CheckCoveredReorder();
        CheckScanFeedback(null);
        static void Expect(bool ok,string message){
            if(!ok)throw new Exception("Stash: "+message);
        }
        Expect(Path.GetFullPath(Storage.FileName).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase),"fixture profile");
        var languages=StorageScan.LocalBadgeLanguages([new("en-US"),new("ar-SA"),new("fr-FR")]);
        Expect(languages.Single().LanguageTag=="fr-FR" && !StorageScan.LocalBadgeLanguages([]).Any(),
            "fallback language for numeric badges only");
        Expect(StorageScan.ParseBadge("287 / 328")==(287,328) && StorageScan.ParseBadge("0/30")==(0,30),
            "numeric badge");
        var culture=System.Globalization.CultureInfo.CurrentCulture;
        try{
            System.Globalization.CultureInfo.CurrentCulture=new("ru-RU");
            var russian=new Windows.Globalization.Language("ru-RU");
            Expect(StorageScan.LocalBadgeLanguages([russian]).Single()==russian &&
                StorageScan.ParseBadge("287\u00a0/\u202f328")==(287,328) &&
                StorageScan.ParseBadge("287 / З28")==default && StorageScan.ParseBadge("З0 / 30")==default,
                "Russian-only badge OCR, including Cyrillic lookalikes");
        }finally{System.Globalization.CultureInfo.CurrentCulture=culture;}
        Expect(StorageScan.ParseBadge("30/29")==(30,29) && StorageScan.ParseBadge("290 / 264")==(290,264),
            "crafting can put either storage tab over capacity");
        foreach(string value in new[]{"","28B/328","287 328","287//328","-1/30","+2/30","2/0","1000/264","01/28","1/1234"})
            Expect(StorageScan.ParseBadge(value)==default,"invalid capacity "+value);
        using(var tile=new Bitmap(222,110)){
            foreach(var name in new[]{"Short Sword","Sabre","Fresh Baguette"}){
                var art=iconProducts.First(p=>p.name==name).variants[0];
                var slot=ReadHubItem(tile,2,2,new(2,2,218,106),-1,null,2,default,true,art,Batch.Evaluate(art));
                Expect(slot?.item.name==(name=="Fresh Baguette"?null:name),"weapon storage accepted wrong artwork for "+name);
            }
        }
        using(var wide=new WideFrame(new Size(5120,1440),CaptureMode.Hub)){
            if(wide.StashReady(NativeStash))throw new Exception("Stale stash crop");
            var plan=wide.NextPlan(CaptureMode.Hub,true);
            Expect(plan.Contains(new Rectangle(1280,0,1210,1292)),"centered DXGI stash request");
            Expect(!wide.StashReady(NativeStash),"uncommitted region");
            wide.Select(CaptureMode.Hub,plan);
            Expect(wide.StashReady(NativeStash),"fresh crop unavailable");
            Expect(wide.NextPlan(CaptureMode.Hub,true).Length==wide.Plan(CaptureMode.Hub).Length,"persistent stash overhead");
        }
        using(var badge=new Bitmap(1210,250)){
            // Independent, compressed header observations, upright dark ink.
            void Glyph(int x,params int[] columns){
                for(int i=0;i<columns.Length;i++)
                for(int j=0;j<16;j++)
                    if((columns[i]&(1<<j))!=0)badge.SetPixel(x+i,216+j,Color.Black);
            }
            using(var g=Graphics.FromImage(badge))g.Clear(Color.White);
            Glyph(1053,32796,49182,64515,56835,51139,50175,49278);
            Glyph(1063,3,3,65535,65535);
            Glyph(1071,8184,16380,49155,49155,49155,32766,4080);
            Glyph(1098,32796,57374,63495,56835,51139,49663,49278);
            Glyph(1108,3,3,65535,65535);
            Glyph(1116,16384,49272,49279,49251,28900,32707,8067);
            Expect(StorageBadge.Read(badge)==default,"missing slash");
            for(int y=0;y<16;y++)badge.SetPixel(1091-(y+2)*10/22,216+y,Color.Black);
            Expect(StorageBadge.Read(badge)==(210,215),"offline capacity");
            // 16:10 has a 1451px grid bottom but only 1440 normalized capture rows.
            using(var tall=new Bitmap(1210,1440)){
                using(var canvas=Graphics.FromImage(tall)){
                    canvas.DrawImageUnscaled(badge,0,0);
                    canvas.FillRectangle(Brushes.Black,96,200,20,45);
                    canvas.FillRectangle(Brushes.Gray,118,200,44,45);
                }
                var clipped=new StorageScan();
                Expect(clipped.Analyze(tall,true)==null && clipped.Blocked=="Uncover scrollbar",
                    "tall capture with hidden scrollbar");
                // A pointer interrupts the thumb just below its narrow visible tip.
                int length=(int)Math.Round(1170d*1208/(22*112));
                using(var canvas=Graphics.FromImage(tall)){
                    canvas.FillRectangle(Brushes.White,1198,560,3,length-24);
                    canvas.FillRectangle(Brushes.White,1198,536,1,3);
                }
                Expect(clipped.Analyze(tall,true)==null && clipped.Blocked=="Uncover scrollbar",
                    "a single stray column completed a clipped thumb");
                using(var canvas=Graphics.FromImage(tall))
                    canvas.FillRectangle(Brushes.White,1199,536,2,3);
                Expect(clipped.Analyze(tall,true)==null && clipped.Blocked=="Pause scrolling",
                    "corroborated thumb tip lost before grid validation");
                // The probe visits 1200, 1197 and 1201 in that order.
                // The centre is covered, so only same-side pairs corroborate.
                using(var canvas=Graphics.FromImage(tall)){
                    canvas.FillRectangle(Brushes.Black,1194,275,11,1165);
                    void Tip(int x,int y){
                        canvas.FillRectangle(Brushes.White,x,y,1,3);
                        canvas.FillRectangle(Brushes.White,x,y+24,1,length-24);
                    }
                    Tip(1200,536);Tip(1197,536);
                    Expect(clipped.Analyze(tall,true)==null && clipped.Blocked=="Uncover scrollbar",
                        "distant thumb tips agreed");
                    Tip(1201,540);
                    Expect(clipped.Analyze(tall,true)==null && clipped.Blocked=="Uncover scrollbar",
                        "inconsistent thumb tips agreed");
                    canvas.FillRectangle(Brushes.Black,1201,275,1,1165);
                    Tip(1201,536);
                    Expect(clipped.Analyze(tall,true)==null && clipped.Blocked=="Pause scrolling",
                        "alternating columns lost matching thumb tips");
                }
            }
            // The scaled leading 1 has a five-column gap. Never publish 10 for 110.
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.White,1053,216,7,16);
            Glyph(1053,3,3,65535,65535);
            Expect(StorageBadge.Read(badge)==default,"ambiguous leading one should require OCR");
            badge.Tag=new Size(1920,1080);
            for(int y=216;y<232;y++)for(int x=1053;x<1057;x++)
                if(badge.GetPixel(x,y).R==0)badge.SetPixel(x,y,Color.FromArgb(123,123,123));
            Expect(StorageBadge.Read(badge)==default,"contrast retry dropped faint hundreds digit");
            badge.Tag=null;
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.White,1053,216,7,16);
            Glyph(1054,3,3,65535,65535);
            Expect(StorageBadge.Read(badge)==(110,215),"clear leading one");
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.Black,1098,216,7,16);
            Expect(StorageBadge.Read(badge)==default,"covered digit");
            using(var g=Graphics.FromImage(badge))g.Clear(Color.White);
            int[] two={32796,57374,63495,56835,51139,49663,49278};
            int[] three={12300,61454,49287,49347,57799,32766,15932};
            int[] eight={15932,32766,57831,49347,57831,32766,15932};
            Glyph(1053,two);
            Glyph(1062,eight);
            Glyph(1071,32771,61443,65027,8131,511,63,7);
            for(int y=0;y<16;y++)badge.SetPixel(1091-(y+2)*10/22,216+y,Color.Black);
            Glyph(1098,three);
            Glyph(1107,two);
            Glyph(1116,eight);
            Expect(StorageBadge.Read(badge)==(287,328),"closed eight in both values");
            badge.Tag=new Size(1920,1080);
            for(int y=216;y<232;y++)for(int x=1107;x<1114;x++)
                if(badge.GetPixel(x,y).R==0)badge.SetPixel(x,y,Color.FromArgb(139,139,139));
            Expect(StorageBadge.Read(badge)==(287,328),"consistent lighter ink");
            Glyph(1107,two);
            Glyph(1097,4);
            Expect(StorageBadge.Read(badge)==(287,328),"scaled three with a single attached pixel");
            Glyph(1097,1);
            Expect(StorageBadge.Read(badge)==default,"noise next to capacity");
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.White,1097,216,1,16);
            Glyph(1105,15932);
            Expect(StorageBadge.Read(badge)==default,"second stroke outside capacity");
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.White,1105,216,1,16);
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.White,1118,222,3,2);
            Expect(StorageBadge.Read(badge)==default,"broken middle of eight");
            Glyph(1116,eight);
            badge.Tag=null;
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.White,1062,216,7,16);
            Glyph(1062,three);
            Expect(StorageBadge.Read(badge)==(237,328),"three mistaken for eight");
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.Black,1118,216,3,16);
            Expect(StorageBadge.Read(badge)==default,"covered eight");
            // Native 265/264. Both sixes have the same closed lower bowl.
            using(var g=Graphics.FromImage(badge))g.Clear(Color.White);
            int[] six={16256,32752,57852,49359,57795,32704,16128};
            Glyph(1053,two);Glyph(1062,six);
            Glyph(1071,49152,49276,49279,49251,61923,32707,8067);
            for(int y=0;y<16;y++)badge.SetPixel(1091-(y+2)*10/22,216+y,Color.Black);
            Glyph(1098,two);Glyph(1107,six);
            Glyph(1116,3840,4032,3184,3102,65535,65535,3072);
            Expect(StorageBadge.Read(badge)==(265,264),"native overflow with rounded sixes");
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.Black,1064,216,3,16);
            Expect(StorageBadge.Read(badge)==default,"covered native six");
            // Dim 1080p weapon storage. OCR can return 16/30 for this badge.
            badge.Tag=new Size(1920,1080);
            using(var g=Graphics.FromImage(badge))g.Clear(Color.FromArgb(181,181,181));
            Glyph(1071,32796,57375,64527,65287,51143,49663,49278);
            Glyph(1080,16256,65520,62462,49375,57799,65473,32640);
            for(int y=0;y<16;y++)badge.SetPixel(1100-(y+2)*10/22,216+y,Color.Black);
            Glyph(1107,28684,61455,57487,49351,57831,32767,32638);
            Glyph(1116,16380,32766,61455,49155,57351,32766,16380);
            Expect(StorageBadge.Read(badge)==(26,30),"dim scaled weapon capacity");
            badge.SetPixel(1083,210,Color.Black);
            Expect(StorageBadge.Read(badge)==default,"occluded dim badge");
            badge.SetPixel(1083,210,Color.FromArgb(181,181,181));
            using(var g=Graphics.FromImage(badge))g.FillRectangle(Brushes.Black,1080,216,7,16);
            Expect(StorageBadge.Read(badge)==default,"occluded scaled six");
            badge.Tag=null;
            using(var g=Graphics.FromImage(badge))g.Clear(Color.FromArgb(170,170,170));
            Glyph(1071,two);
            Glyph(1080,three);
            for(int y=0;y<16;y++)badge.SetPixel(1100-(y+2)*10/22,216+y,Color.Black);
            Glyph(1107,three);
            Glyph(1116,8184,32766,57351,49155,57351,32766,16380);
            Expect(StorageBadge.Read(badge)==(23,30),"dim native weapon capacity");
            badge.SetPixel(1080,238,Color.Black);
            Expect(StorageBadge.Read(badge)==default,"broken native bottom margin");
            // Independent 2160p observations, one row lower with ten-pixel pitch.
            void HighBadge(bool cached){
                using(var g=Graphics.FromImage(badge))g.Clear(Color.White);
                for(int y=0;y<16;y++)badge.SetPixel(1087-(y+2)*10/22,217+y,Color.Black);
                void Digit(int x,params int[] columns){
                    for(int i=0;i<columns.Length;i++)
                        for(int y=0;y<16;y++)
                            if((columns[i]&(1<<y))!=0)badge.SetPixel(x+i,217+y,Color.Black);
                }
                Digit(1045,two);
                if(cached){
                    Digit(1055,1920,2016,1656,1550,32767,65535,1536);
                    Digit(1065,0,3,3,65535,32767,0,0);
                }else{
                    Digit(1055,16384,49276,49279,57443,29155,16323,8067);
                    Digit(1065,two);
                }
                Digit(1096,49182,61471,64515,52995,50151,49407,16412);
                Digit(1106,24576,49279,49279,24803,32739,16323,3840);
                if(cached)Digit(1116,49182,61471,64515,52995,50151,49407,16412);
                else Digit(1116,16384,49279,49279,24803,32739,16323,3841);
            }
            badge.Tag=new Size(5120,2160);
            HighBadge(true);
            Expect(StorageBadge.Read(badge)==(241,252),"2160p three-digit capacity");
            badge.SetPixel(1053,222,Color.Black);
            Expect(StorageBadge.Read(badge)==default,"2160p covered gutter");
            HighBadge(false);
            Expect(StorageBadge.Read(badge)==(252,255),"2160p second layout");
            badge.SetPixel(1087,217,Color.White);
            Expect(StorageBadge.Read(badge)==default,"2160p broken slash");
            var sample=new byte[100*44];
            Array.Fill(sample,(byte)181);
            Expect(StorageScan.BadgeStart(sample)==8,"preserve wide badge");
            foreach(int row in new[]{10,37})Array.Fill(sample,(byte)22,row*100+8,18);
            Expect(StorageScan.BadgeStart(sample)==26,"trim both dark margins");
            sample[3712]=181;
            Expect(StorageScan.BadgeStart(sample)==8,"keep possible leading digit");
            Array.Fill(sample,(byte)181,3708,18);
            Expect(StorageScan.BadgeStart(sample)==8,"inconsistent badge edges");
        }
        foreach(string tag in new[]{"ru-RU","zh-Hans","zh-Hant","ja-JP","ko-KR","el-GR"}){
            var fallback=new Windows.Globalization.Language(tag);
            var local=StorageScan.LocalBadgeLanguages([fallback,new("fr-FR")]).ToArray();
            Expect(local.Length==2 && local[0].LanguageTag=="fr-FR" && local[1]==fallback,"badge fallback "+tag);
        }
        var weaponScan=new StorageScan(weapons:true);
        var sword=new Stock("Longsword",1,525);
        var bad=new Shelf(1,30,new(){[1]=sword with{Units=90}});
        Expect(!weaponScan.Merge(bad) && !weaponScan.Merge(bad),"weapon counted ammo");
        var one=new Shelf(1,30,new(){[5]=sword});
        Expect(!weaponScan.Merge(one) && weaponScan.Merge(one) && weaponScan.Current.Vendor==525,"weapon value");
        var empty=new Shelf(0,30,new());
        Expect(!weaponScan.Merge(empty) && weaponScan.Merge(empty) && weaponScan.Current.Vendor==0,"empty weapon tab");
        var a=new Stock("Gold Key",2,2560);
        var b=new Stock("Silver Key",1,1260);
        var c=new Stock("Bronze Key",5,460);
        foreach(int cap in new[]{80,255,500,1250}){
            var scan=new StorageScan();
            void Twice(int count,params (int id,Stock item)[] parts){
                var frame=new Shelf(count,cap,parts.ToDictionary(x=>x.id,x=>x.item));
                scan.Merge(frame);scan.Merge(frame);
            }
            Twice(3,(1,a),(2,b));
            Expect(scan.Current.Missing==1,"partial");
            Twice(3,(2,b),(3,a));
            var old=scan.Current;
            Expect(old.Complete && old.Vendor==11500,"identical stacks or overlap");
            Twice(3,(2,b));
            Expect(scan.Current==old,"tooltip removed stock");
            scan.Merge(new(3,cap,new(){[1]=b,[2]=a}));
            Expect(scan.Verifying && scan.Current==old,"single frame committed");
            Twice(3,(1,a),(2,b));
            Expect(scan.Current==old && !scan.Verifying,"transient conflict");
            Twice(3,(1,b),(2,a));
            Expect(scan.Current.Missing==1 && !scan.Current.Slots.ContainsKey(3),"reorder mixed scans");
            Twice(3,(1,b),(2,a),(3,a));
            Expect(scan.Current.Vendor==old.Vendor && old.Slots[1]==a,"reorder changed value");
            Twice(4,(1,c),(2,b));
            Expect(scan.Current.Slots.Count==2 && scan.Current.Missing==2,"insert");
            Twice(2,(1,c),(2,a));
            Expect(scan.Current.Complete && scan.Current.Vendor==7420,"remove");
            Twice(2,(1,c with {Units=2}),(2,a));
            Expect(scan.Current.Vendor==6040,"quantity update");
            Twice(2,(cap-1,b),(cap,c));
            Expect(scan.Current.Slots.Count==2 && scan.Current.Slots.ContainsKey(cap),"detached view");
            // Scroll straight from the first to the last row, then back.
            Twice(4,(1,a),(2,b));
            Twice(4,(cap-1,c),(cap,a));
            Twice(4,(1,a),(2,b));
            Expect(scan.Current.Slots.Count==4 && scan.Current.Complete,"fast reverse scroll lost slots");
            var snapshot=scan.Current;
            Twice(4,(1,c));
            Twice(4);
            Twice(4,(1,a),(2,b));
            Expect(scan.Current==snapshot,"occluded frame cleared stash");
            Twice(4,(1,a with {Units=3}),(2,b));
            Expect(scan.Current.Complete && scan.Current.Vendor==snapshot.Vendor+2560,"quantity cleared other rows");
            Twice(4,(1,c),(2,b));
            Expect(scan.Current.Slots[1]==c && scan.Current.Complete,"local replacement");
            Twice(0);
            Expect(scan.Current.Complete && scan.Current.Vendor==0,"empty");
        }
        using(var tile=new Bitmap(110,112)){
            using var brush=Graphics.FromImage(tile);
            brush.Clear(Color.Black);
            brush.DrawLine(Pens.White,0,3,109,3);
            if(StorageScan.StorageRims(tile,2,3))throw new Exception("Stash accepted a half-covered slot");
            brush.DrawLine(Pens.White,0,108,109,108);
            Expect(StorageScan.StorageRims(tile,2,3),"last row lost");
        }
        // Replacing a stack in a different slot keeps the capacity badge unchanged.
        // Partial scrolls and disagreeing pages must not evict the other identical key.
        var relocation=new StorageScan();
        var beforeMove=new Shelf(3,80,new(){[1]=a,[2]=a,[3]=b});
        relocation.Merge(beforeMove);relocation.Merge(beforeMove);
        var original=relocation.Current;
        var fragment=new Shelf(3,80,new(){[4]=c});
        var afterMove=new Shelf(3,80,new(){[1]=a,[3]=b,[4]=c});
        var obscured=new Shelf(3,80,new(afterMove.Read));
        obscured.Unread[2]=new(179,275);
        var partialMove=afterMove with {Partial=true,Titled=4};
        Expect(!relocation.Merge(fragment) && !relocation.Merge(fragment) &&
            !relocation.Merge(partialMove) && !relocation.Merge(partialMove) &&
            !relocation.Merge(obscured) && !relocation.Merge(obscured) &&
            !relocation.Merge(afterMove with {Read=new(){[2]=a,[3]=b,[4]=c}}) &&
            !relocation.Merge(afterMove) && relocation.Current==original && relocation.Verifying,
            "single displaced slot accepted without two matching full pages");
        Expect(relocation.Merge(afterMove) && !relocation.Verifying && relocation.Current.Complete &&
            relocation.Current.Vendor==8680 && relocation.Current.Slots[1]==a && relocation.Current.Slots[4]==c &&
            !relocation.Current.Slots.ContainsKey(2) && original.Slots[2]==a && original.Vendor==11500,
            "single displaced slot left the old stack or stalled verification");

        // A swap can look like an extra copy when the old source is under a tooltip.
        // Missing rims can omit the slot altogether instead of marking it unreadable.
        foreach(bool marked in new[]{false,true})
        foreach(bool swap in new[]{true,false}){
            var scan=new StorageScan();
            var initial=new Shelf(3,80,new(){[1]=a,[2]=b,[3]=a});
            scan.Merge(initial);scan.Merge(initial);
            var prior=scan.Current;
            var hidden=new Shelf(3,80,new(){[2]=a,[3]=a});
            if(marked)hidden.Unread[1]=new(67,275);
            Expect(!scan.Merge(hidden) && !scan.Merge(hidden) && !scan.Merge(hidden) &&
                scan.Current==prior && prior.Vendor==11500 && scan.Verifying,
                "covered source published a duplicate stack");
            var clear=new Shelf(3,80,new(){[1]=swap?b:a,[2]=a,[3]=a});
            Expect(!scan.Merge(clear) && scan.Current==prior && scan.Merge(clear) && !scan.Verifying &&
                scan.Current.Complete && scan.Current.Vendor==(swap?11500:15360) &&
                scan.Current.Slots[1]==(swap?b:a) && scan.Current.Slots[2]==a && scan.Current.Slots[3]==a &&
                prior.Slots[2]==b,"lost a legitimate identical stack after uncovering the source");
        }

        // A swap of two stacks of the same item only changes their quantities.
        foreach(bool titleOnly in new[]{false,true})
        foreach(bool marked in new[]{false,true})
        foreach(bool swap in new[]{true,false}){
            var scan=new StorageScan();
            Stock small=new("Saffron Flower",3,10),large=small with {Units=15};
            int source=titleOnly?20:10;
            var initial=new Shelf(2,80,new(){[9]=small,[source]=large});
            scan.Merge(initial);scan.Merge(initial);
            var prior=scan.Current;
            var hidden=new Shelf(2,80,new(){[9]=large}){Partial=titleOnly,Titled=titleOnly?9:0};
            if(marked)hidden.Unread[source]=new(1075,titleOnly?387:275);
            Expect(!scan.Merge(hidden) && !scan.Merge(hidden) && scan.Verifying &&
                scan.Current==prior && prior.Vendor==180,"covered quantity swap counted 30 instead of 18");
            var clear=new Shelf(2,80,new(){[9]=large,[source]=swap?small:large});
            Expect(!scan.Merge(clear) && scan.Merge(clear) && !scan.Verifying && scan.Current.Complete &&
                scan.Current.Vendor==(swap?180:300) && scan.Current.Slots[9]==large &&
                scan.Current.Slots[source]==(swap?small:large),"clear quantity change not confirmed");
            var distinct=hidden with {Read=new(){[9]=small with {Units=6}}};
            Expect(!scan.Merge(distinct) && scan.Merge(distinct) && scan.Current.Slots[9].Units==6,
                "ordinary quantity change lost while another slot was covered");
        }

        // A tooltip can hide both the scrollbar and the old source slot.
        // The covered source may be outside the row that supplied the title.
        foreach(int source in new[]{10,20,30,80})
        foreach(bool swap in new[]{true,false}){
            var scan=new StorageScan();
            Stock high=new("A",1,1000),low=new("B",1,100),left=new("C",1,50),right=new("D",1,60);
            var initial=new Shelf(6,80,new(){[1]=left,[2]=right,[9]=low,[source]=high,[11]=left,[12]=right});
            scan.Merge(initial);scan.Merge(initial);
            var prior=scan.Current;
            int id=StorageScan.AnchorSlot(prior,new(){[0]=left,[1]=right,[10]=left,[11]=right},8);
            Expect(id==9 && prior.Vendor==1320,"title anchor and original value");
            var tip=new Shelf(6,80,new(){[id]=high}){Partial=true,Titled=id};
            tip.Unread[id]=new(963,275);
            Expect(!scan.Merge(tip) && !scan.Merge(tip) && scan.Verifying && scan.Current==prior &&
                scan.Current.Vendor==1320,$"partial title duplicated an unmarked stack from {source}");
            var clear=new Shelf(6,80,new(initial.Read){[9]=high,[source]=swap?low:high});
            Expect(!scan.Merge(clear) && scan.Merge(clear) && !scan.Verifying && scan.Current.Complete &&
                scan.Current.Vendor==(swap?1320:2220) && scan.Current.Slots[9]==high &&
                scan.Current.Slots[source]==(swap?low:high),"clear readings did not resolve a partial title");
            var clean=tip with {Read=new(){[id]=new("E",1,500)}};
            Expect(!scan.Merge(clean) && scan.Merge(clean) && scan.Current.Slots[id].Name=="E",
                "unambiguous partial title stopped updating a confirmed slot");
        }

        // Scroll away from a covered quantity change and back. A real increase,
        // decrease or swap must settle when both stacks become visible again.
        foreach(int cap in new[]{80,255,500,1250})
        foreach(bool titleOnly in new[]{false,true})
        foreach(bool reverse in new[]{false,true})
        foreach(bool swap in new[]{false,true}){
            var scan=new StorageScan();
            Stock left=new("Saffron Flower",reverse?15:3,10),right=left with {Units=18-left.Units};
            var top=new Shelf(3,cap,new(){[9]=left,[10]=right});
            var bottom=new Shelf(3,cap,new(){[cap]=a});
            scan.Merge(top);scan.Merge(top);scan.Merge(bottom);scan.Merge(bottom);
            var prior=scan.Current;
            var hidden=new Shelf(3,cap,new(){[9]=right}){Partial=titleOnly,Titled=titleOnly?9:0};
            for(int i=0;i<8;i++){
                Expect(!scan.Merge(hidden) && !scan.Merge(hidden) && !scan.Merge(bottom) &&
                    !scan.Merge(bottom) && scan.Current==prior,"scroll committed a covered change");
            }
            var clear=new Shelf(3,cap,new(){[9]=right,[10]=swap?left:right});
            Expect(!scan.Merge(clear) && scan.Merge(clear) && !scan.Verifying && scan.Current.Complete &&
                scan.Current.Cached.Count==0 && scan.Current.Slots[9]==right &&
                scan.Current.Slots[10]==clear.Read[10] && scan.Current.Slots[cap]==a &&
                scan.Current.Vendor==prior.Vendor+(swap?0:(right.Units-left.Units)*10),
                "scroll prevented a confirmed same-name change");
            Expect(!scan.Merge(bottom) && !scan.Merge(clear),"stable pages were published again");
        }

        // A single prior observation of either side cannot confirm half a swap.
        // Include uninterrupted reads, a missing rim and a title-only scan.
        foreach(int cover in new[]{0,1,2})
        foreach(bool leadRight in new[]{false,true})
        foreach(bool reverse in new[]{false,true}){
            var scan=new StorageScan();
            Stock left=new("Saffron Flower",reverse?15:3,10),right=left with {Units=18-left.Units};
            var initial=new Shelf(2,80,new(){[9]=left,[10]=right});
            scan.Merge(initial);scan.Merge(initial);
            var prior=scan.Current;
            var ahead=leadRight?left:right;
            var interim=new Shelf(2,80,new(){[9]=ahead,[10]=ahead});
            Expect(!scan.Merge(interim) && scan.Current==prior,"published an unconfirmed interim quantity");
            if(cover!=0){
                int id=leadRight?10:9;
                var hidden=new Shelf(2,80,new(){[id]=ahead}){Partial=cover==2,Titled=cover==2?id:0};
                Expect(!scan.Merge(hidden) && !scan.Merge(hidden) && scan.Verifying && scan.Current==prior,
                    "published an obscured swap");
            }
            var clear=new Shelf(2,80,new(){[9]=right,[10]=left});
            Expect(!scan.Merge(clear) && scan.Current==prior,
                $"first clear scan published half a swap: {scan.Current.Vendor} instead of 180");
            Expect(scan.Merge(clear) && !scan.Verifying && scan.Current.Complete &&
                scan.Current.Slots[9]==right && scan.Current.Slots[10]==left && scan.Current.Vendor==180,
                "same-name swap did not settle on the second clear scan");
        }

        // An unrelated unreadable key still shows that its row is in view.
        // Slot 250 itself may have no rim while moving a stack across the row break.
        foreach(bool reverse in new[]{false,true}){
            Stock small=new("Saffron Flower",3,10),large=small with {Units=15};
            int source=reverse?251:250,target=reverse?250:251,marker=reverse?252:249;
            var scan=new StorageScan();
            var initial=new Shelf(4,255,new(){[249]=a,[250]=small,[251]=large,[252]=a});
            scan.Merge(initial);scan.Merge(initial);
            var prior=scan.Current;
            var hidden=new Shelf(4,255,new(){[target]=initial.Read[source],[reverse?249:252]=a});
            hidden.Unread[marker]=reverse?new(179,387):new(963,275);
            Expect(!scan.Merge(hidden) && !scan.Merge(hidden) && scan.Current==prior && scan.Verifying,
                $"unread key row omitted from visible range, value {scan.Current.Vendor} vs {prior.Vendor}");
            var clear=new Shelf(4,255,new(initial.Read){[250]=large,[251]=small});
            Expect(!scan.Merge(clear) && scan.Merge(clear) && scan.Current.Vendor==prior.Vendor &&
                scan.Current.Slots[source]==initial.Read[target] && scan.Current.Slots[target]==initial.Read[source],
                "row-edge swap failed to settle");
        }

        // Same art in adjacent key slots requires an unambiguous row.
        var layout=new Storage{Capacity=80,Used=10,Slots=new(){[1]=a,[2]=b,[11]=c,[12]=b}};
        var neighbours=new Dictionary<int,Stock>{{-10,a},{-9,b},{0,c},{1,b}};
        Expect(StorageScan.AnchorSlot(layout,neighbours,8)==19,"covered scrollbar");
        layout.Manual.Add(12);
        layout.Cached.Add(12);
        Expect(StorageScan.AnchorSlot(layout,neighbours,8)==0,"manual estimates cannot locate a covered row");
        layout.Slots[13]=a;
        neighbours[2]=a;
        layout.Slots[12]=c;
        Expect(StorageScan.AnchorSlot(layout,neighbours,8)==19,"manual mismatches cannot reject four measured anchors");
        layout.Slots.Remove(13);
        neighbours.Remove(2);
        layout.Slots[12]=b;
        layout.Manual.Clear();
        layout.Cached.Clear();
        foreach(var p in neighbours)layout.Slots[41+p.Key]=p.Value;
        Expect(StorageScan.AnchorSlot(layout,neighbours,8)==0,"repeated layout must be ambiguous");
        var markers=new StorageScan{Current=layout};
        var visible=new Shelf(10,80,new());
        visible.Unread.Add(19,new Point(963,387));
        visible.Unread.Add(1,new Point(67,275));
        Expect(markers.Markers(visible).Length==0,"transient marker");
        Expect(markers.Markers(visible).Single()==new Point(963,387),"wrong marker");
        var key=new Stock("Jacques Folly Key",1,8212);
        var titled=new Shelf(10,80,new(){[19]=key}){Titled=19};
        markers.Merge(titled);markers.Merge(titled);
        Expect(markers.Current.Slots[19]==key && markers.Markers(visible).Length==0,"confirmed key still marked");
        // Reproduces a key tooltip obscuring the scrollbar. The other
        // visible key must survive OCR, confirmation and pointer exit.
        var view=new StorageScan{Current=new Storage{Used=5,Capacity=80}};
        var all=new Shelf(5,80,new());
        all.Unread[18]=new(851,387);
        all.Unread[19]=new(963,387);
        all.Unread[20]=new(1075,387);
        view.Markers(all);
        Expect(view.Markers(all).Length==3,"initial visible keys");
        var waiting=new Shelf(5,80,new()){Partial=true};
        waiting.Unread[18]=all.Unread[18];
        waiting.Unread[19]=all.Unread[19];
        Expect(!view.Merge(waiting) && view.Markers(waiting).Length==2,"waiting for title");
        var partial=waiting with {Titled=19,Read=new(){[19]=key}};
        view.Merge(partial);
        Expect(view.Markers(partial).Length==2,"first title sample");
        view.Merge(partial);
        Expect(view.Markers(partial).Single()==all.Unread[18],"sibling marker lost");
        Expect(view.Markers(all).Length==2,"covered marker did not return");
        var moved=new Shelf(5,80,new());
        moved.Unread[18]=new(851,275);
        Expect(view.Markers(moved).Length==0,"marker followed stale position");
        var baseline=new Storage{Capacity=80,Used=6,Slots=new(){[1]=a,[2]=b,[3]=c,[4]=a,[5]=key,[6]=b}};
        var page=new Shelf(6,80,new(){[1]=a,[2]=b,[3]=c,[4]=a});
        page.Unread.Add(5,new(515,275));
        var restored=new StorageScan(saved:baseline);
        for(int pass=0;pass<2;pass++){
            restored.Merge(page);restored.Markers(page);
            Expect(restored.Merge(page) && restored.Current.SavedScan &&
                restored.Current.Cached.SetEquals(new[]{5,6}) && restored.Markers(page).Length==0,
                "reopening a finished scan requested more hovers");
            if(pass==0)restored=new StorageScan(saved:restored.Current);
        }
        var revised=page with {Read=new(){[1]=a with {Units=a.Units+1}}};
        restored.Merge(revised);restored.Merge(revised);
        Expect(!restored.Current.SavedScan,"changed stack retained saved status");
        var reopen=new StorageScan(saved:new Storage{Capacity=80,Used=6,Slots=new(baseline.Slots),Cached=new(){5,6}});
        Expect(!reopen.Merge(page),"resume on one frame");
        reopen.Markers(page);
        Expect(reopen.Merge(page) && reopen.Current.Complete && reopen.Current.Vendor==baseline.Vendor &&
            reopen.Current.Cached.SetEquals(new[]{5,6}) && reopen.Markers(page).Single()==page.Unread[5],"cached key not marked");
        var covered=new Shelf(6,80,new()){Partial=true};
        covered.Unread[5]=page.Unread[5];
        Expect(reopen.Markers(covered).Single()==page.Unread[5],"covered cached key lost");
        Expect(!reopen.ReviewReady,"prompted for hover before scrolling");
        var nextPage=new Shelf(6,80,new());
        nextPage.Unread[6]=new(627,275);
        reopen.Merge(nextPage);
        reopen.Markers(nextPage);
        Expect(!reopen.ReviewReady,"transient slot counted for review");
        reopen.Markers(nextPage);
        Expect(reopen.ReviewReady,"remaining slots not ready after scrolling");
        var retitle=new Shelf(6,80,new(){[5]=b}){Partial=true,Titled=5};
        reopen.Merge(retitle);reopen.Merge(retitle);
        Expect(reopen.Markers(page).Length==0 && reopen.Current.Slots[5]==b && reopen.Current.Cached.SetEquals(new[]{6}) && baseline.Slots[5]==key,
            "a newly verified title must supersede a cached key");
        foreach(var changed in new[]{page with {Used=7},page with {Capacity=100},
            page with {Read=new(){[1]=c,[2]=a,[3]=b,[4]=a}},page with {Read=new(){[1]=a,[4]=a}}}){
            var reject=new StorageScan(saved:baseline);
            reject.Merge(changed);reject.Merge(changed);
            Expect(reject.Current.Cached.Count==0 && !reject.Current.Slots.ContainsKey(5),"unsafe restore");
        }
        var fresh=new StorageScan();
        fresh.Merge(page);fresh.Merge(page);
        Expect(fresh.Current.Missing==2,"manual rescan must not reuse entries");
        var now=DateTimeOffset.UtcNow;
        Bid Order(int n,int price,string side="buy")=>new(a.Name,price,n,now.AddHours(1),now,1,"key",side);
        using var owner=new Loot();
        if(Environment.GetEnvironmentVariable("STASH_PIT_KEY") is string file)CheckStashKey(owner,file);
        // Reopening the stash can leave only the destination cached. Accepting
        // a covered move into it would mark both stacks fresh in daily history.
        {
            Stock low=new("Saffron Flower",3,10),high=low with {Units=15},mid=low with {Units=7};
            var initial=new Shelf(6,255,new(){[241]=a,[242]=a,[250]=high,[251]=low,[252]=b,[255]=mid});
            var top=new Shelf(6,255,new(initial.Read));
            top.Read.Remove(251);
            owner.storage=new();
            var seed=new StorageScan();
            seed.Merge(initial);seed.Merge(initial);
            owner.RecordStorage(seed.Current);
            owner.hubPerf.Drain();
            var first=new StorageScan(saved:Storage.Load());
            Expect(!first.Merge(top) && first.Merge(top) && first.Current.SavedScan &&
                first.Current.Cached.SetEquals(new[]{251}),"last-row cache restore");
            owner.RecordStorage(first.Current);
            owner.hubPerf.Drain();
            var snapshot=Storage.Load();
            // Two stale stacks are not proof of a move. A fresh title must still
            // correct one of them, leaving the other cached and out of history.
            var thin=new Shelf(6,255,new(top.Read));
            thin.Read.Remove(250);
            var pair=new StorageScan(saved:snapshot);
            pair.Merge(thin);pair.Merge(thin);
            var corrected=new Shelf(6,255,new(){[251]=high}){Partial=true,Titled=251};
            Expect(pair.Current.Cached.SetEquals(new[]{250,251}) && !pair.Merge(corrected) &&
                pair.Merge(corrected) && pair.Current.Slots[251]==high && pair.Current.Cached.SetEquals(new[]{250}) &&
                !pair.Current.SavedScan,"second cached copy blocked a fresh title");
            owner.RecordStorage(pair.Current);
            owner.hubPerf.Drain();
            Expect(Storage.Load().History.Last().Vendor==snapshot.Vendor,"cached copy entered daily history");
            foreach(int cover in new[]{0,1,2}){
                var scan=new StorageScan(saved:snapshot);
                Expect(!scan.Merge(top) && scan.Merge(top) && scan.Current.Cached.SetEquals(new[]{251}),
                    "cached destination became fresh after restart");
                var prior=scan.Current;
                var hidden=new Shelf(6,255,new(){[251]=high}){Partial=cover==2,Titled=cover==2?251:0};
                if(cover==0)hidden.Read[241]=a;
                if(cover==1)hidden.Unread[250]=new(1075,275);
                Expect(!scan.Merge(hidden) && !scan.Merge(hidden) && scan.Current==prior && scan.Verifying,
                    $"cached destination duplicated slot 250, cover={cover}, value={scan.Current.Vendor}");
                var clear=new Shelf(6,255,new(initial.Read){[250]=mid,[251]=high,[255]=low});
                Expect(!scan.Merge(clear) && scan.Merge(clear) && scan.Current.Vendor==snapshot.Vendor &&
                    scan.Current.Complete && scan.Current.Cached.Count==0 && !scan.Verifying &&
                    clear.Read.All(p=>scan.Current.Slots[p.Key]==p.Value),"last-row rotation lost a stack");
                owner.RecordStorage(scan.Current);
                owner.hubPerf.Drain();
                var loaded=Storage.Load();
                Expect(loaded.Cached.Count==0 && loaded.Vendor==snapshot.Vendor &&
                    loaded.History.Last().Vendor==snapshot.Vendor && clear.Read.All(p=>loaded.Slots[p.Key]==p.Value),
                    "saved last-row rotation or daily value changed after reload");
            }
        }

        owner.storage=new(){Capacity=80,Used=2,Slots=new(){[1]=a,[2]=a}};
        var orders=new List<Bid>{Order(3,3000),Order(1,6000),Order(8,1000),Order(10,9000,"sell")};
        var h=Holdings(owner.storage,orders.ToLookup(v=>v.Name)).Single();
        Expect(h.Units==4 && h.Demand==12 && h.Profit==(4,4760),"profit by order depth");
        owner.marketSnapshot=new(){[a.Name]=orders};
        owner.RecordStorage(new(){Seen=DateTime.Now,Capacity=80,Used=2,Slots=new(){[1]=a,[2]=a}});
        owner.RecordStorage(new(){Seen=DateTime.Now,Capacity=80,Used=3,Slots=new(){[1]=a,[2]=a}});
        owner.hubPerf.Drain();
        var saved=Storage.Load();
        Expect(saved.History.Count==1 && saved.History[0].Premium==4760 && saved.Missing==1,"history must exclude partial scans");
        owner.RecordStorage(new(){Seen=DateTime.Now.AddDays(1),Capacity=80,Used=2,Slots=new(){[1]=a,[2]=a},Cached=new(){2}});
        owner.hubPerf.Drain();
        var persisted=Storage.Load();
        Expect(persisted.Cached.SetEquals(new[]{2}) && persisted.History.Count==1,"cached data entered history");
        Expect(persisted.SavedScan,"legacy completed scan not retained");
        using var panel=new TradePanel(owner,null,true,true);
        panel.CheckStorageUi();
        Console.WriteLine("PASS stash reorder, conflicts, overlap, quantities, capacity, quotes and navigation");
    }
    sealed partial class TradePanel {
        public void CheckWeaponPanel(string dir){
            using var bmp=new Bitmap(Width,Height);
            DrawToBitmap(bmp,ClientRectangle);
            if(!weaponView || stock.Length!=4 || stock.Sum(h=>h.Units)!=30)throw new Exception("Wrong F8 tab");
            bmp.Save(Path.Combine(dir,$"Weapons-{Width}.png"));
            hits.Single(h=>h.rect.Contains(Pad+20,StockHeader+StockMeta/2)).click();
            if(weaponView || stock.Length!=12)throw new Exception("Cannot return to general");
            DrawToBitmap(bmp,ClientRectangle);
            hits.Single(h=>h.rect.Contains(Pad+(Small?76:Math.Clamp(Inner/8,91,140))+20,StockHeader+StockMeta/2)).click();
            if(!weaponView || stock.Length!=4)throw new Exception("Cannot return to weapons");
            stockPage=2;
            LayoutStorageSearch();
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,$"Weapons-review-{Width}.png"));
        }
        public void PreviewSelection(Bitmap frame,string path){
            foreach(int page in new[]{1,2,0}){
                stockPage=page;
                LayoutStorageSearch();
                DrawToBitmap(frame,ClientRectangle);
                if(page!=0)frame.Save(Path.Combine(path,(page==1?"History-":"Review-")+Width+".png"));
            }
            var key=shownStock.Single(h=>h.Name=="Jacques Folly Key");
            ViewBids(key);
            DrawToBitmap(frame,ClientRectangle);
            if(selected!=key.Name || side!="buy" || available!=3 || quantity!=3 || LevelY+LevelCount*LevelH>SliderRow.Top)
                throw new Exception("Stash trade must respect stock and leave room for quantity");
            frame.Save(Path.Combine(path,"Stash-Trading-"+Width+".png"));
            if(!BackToStorage() || !StorageList)throw new Exception("Return from stash trade");
            DrawToBitmap(frame,ClientRectangle);
            hits.Find(x=>x.rect.Contains(Pad+20,StockStart+StockRow+3)).click();
            DrawToBitmap(frame,ClientRectangle);
            if(Picked.Name!="The Pit Key" || SideDetails==compactDetails)throw new Exception("Stash selection");
            frame.Save(Path.Combine(path,"Selected-"+Width+".png"));
            Reload();
            if(Picked.Name!="The Pit Key")throw new Exception("Refresh reset selection");
            if(compactDetails)BackToStorage();
            var snapshot=owner.marketSnapshot;
            try{
                owner.marketSnapshot=new();
                Reload();
                DrawToBitmap(frame,ClientRectangle);
                if(shownStock.Length!=owner.storage.Slots.Count || Picked.Best!=null || Picked.Profit.extra!=0)
                    throw new Exception("Unavailable feed should preserve stock without quotes");
                query.Text="Damp Rag";
                DrawToBitmap(frame,ClientRectangle);
                if(Picked.Name!="Damp Rag" || Picked.Demand!=0)throw new Exception("No bid item");
                query.Text="missing test item";
                DrawToBitmap(frame,ClientRectangle);
                if(Picked!=null)throw new Exception("Stale selection on empty filter");
            }finally{
                owner.marketSnapshot=snapshot;
                query.Clear();
                Reload();
            }
        }
        public void CheckStorageUi(){
            var day=new DateTime(2026,12,20);
            var history=new Storage();
            foreach(int age in new[]{-1,0,2,6,7,29,30})
                history.History.Add(new(day.AddDays(-age),100,null,1,80));
            history.History.Add(new(day.AddHours(4),250,50,2,80));
            var week=HistoryDays(history,day,7);
            var month=HistoryDays(history,day,30);
            if(week.Length!=7 || week[0].Vendor!=250 || week[1]!=null || week[6].Seen!=day.AddDays(-6) ||
                month[29].Seen!=day.AddDays(-29) || month.Count(v=>v!=null)!=5)
                throw new Exception("Stash bars must preserve gaps and use the latest scan on the left");
            Size=new(1280,720);
            query.Text="Gold";
            using var bmp=new Bitmap(Width,Height);
            DrawToBitmap(bmp,ClientRectangle);
            if(shownStock.Length!=1)throw new Exception("Stash search");
            var row=hits.Find(h=>h.rect.Contains(SX(34),StockStart+StockRow/2));
            var companion=hits.Find(h=>h.rect.Contains(TableRight-TableWidth/16,StockStart+StockRow/2));
            if(row.click==null || companion.click==null || row.click==companion.click)
                throw new Exception("Stash row and Companion need distinct actions");
            row.click();
            DrawToBitmap(bmp,ClientRectangle);
            if(!SideDetails || compactDetails || Picked.Name!="Gold Key" || focusedItem!=null)
                throw new Exception("Stash row should select without opening Trading Post");
            var link=hits.Last();
            if(link.rect.Left<=TableRight || link.click==companion.click)throw new Exception("Missing order detail action");
            link.click();
            DrawToBitmap(bmp,ClientRectangle);
            if(quantity!=4 || available!=4 || !BackToStorage() || query.Text!="Gold")throw new Exception("Stash trade return");
            if(shownStock.Single().Units!=4 || shownStock.Single().Demand!=12)
                throw new Exception("Owned and wanted must remain separate");
            var now=DateTimeOffset.UtcNow;
            var bid=Picked.Best;
            if(Expiry(bid with{Expires=now.AddSeconds(12)},now)!="1m" ||
                Expiry(bid with{Expires=now.AddMinutes(74)},now)!="1h 14m" ||
                Expiry(bid with{Expires=now.AddHours(49)},now)!="2d 1h" ||
                Expiry(bid with{Expires=now},now)!="Expired")throw new Exception("Order expiry");
            Size=new(647,526);
            DrawToBitmap(bmp,ClientRectangle);
            hits.Find(x=>x.rect.Contains(SX(20),StockStart+StockRow/2)).click();
            DrawToBitmap(bmp,ClientRectangle);
            if(!compactDetails || !BackToStorage() || compactDetails || query.Text!="Gold")throw new Exception("Compact detail return");
            foreach(int page in new[]{1,2,0}){
                stockPage=page;
                RefreshStorage();
                DrawToBitmap(bmp,ClientRectangle);
            }
            query.Clear();
            stockPage=2;
            foreach(var (weapons,used,cap) in new[]{(false,290,264),(true,56,30)}){
                var store=new Storage{Used=used,Capacity=cap,Slots=Enumerable.Range(1,used-1)
                    .ToDictionary(i=>i,i=>new Stock(weapons?"Sabre":"Flour",1,10))};
                if(weapons)owner.weaponStorage=store;else owner.storage=store;
                SelectStorage(weapons);
                reviewId=stockOffset=0;
                Reload();
                DrawToBitmap(bmp,ClientRectangle);
                int cell=Math.Max(24,StockRow*2/3);
                hits.Single(h=>h.rect.Contains(SX(65),StockControls+5*cell+2)).click();
                int visible=Math.Max(1,(Height-StockControls-38)/cell);
                if(reviewId!=used || (stockOffset+visible)*(weapons?5:10)<used)
                    throw new Exception($"F8 cannot reach overflow slot {used}");
            }
        }
    }
}
