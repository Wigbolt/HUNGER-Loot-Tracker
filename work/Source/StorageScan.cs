// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

partial class Loot {
    record Stock(string Name,int Units,int Price);
    record Valuation(DateTime Seen,long Vendor,long? Premium,int Used,int Capacity);
    sealed class Storage {
        public int Used {get;set;}
        public int Capacity {get;set;}
        // Crafting can exceed the unlocked capacity. Keep the badge limit for
        // display and history, but include every occupied slot in the grid.
        [System.Text.Json.Serialization.JsonIgnore]
        public int GridSize=>Math.Max(Used,Capacity);
        public DateTime Seen {get;set;}
        public Dictionary<int,Stock> Slots {get;set;}=new();
        public HashSet<int> Cached {get;set;}=new();
        // Manual estimates occupy a slot but cannot establish a layout or a swap.
        public HashSet<int> Manual {get;set;}=new();
        // Presentation only. Cached slots never count as fresh evidence for history.
        public bool? FromCompleteScan {get;set;}
        [System.Text.Json.Serialization.JsonIgnore]
        public bool SavedScan=>FromCompleteScan==true && Complete && Cached.Count>0;
        public List<Valuation> History {get;set;}=new();
        [System.Text.Json.Serialization.JsonIgnore]
        public bool HistoryPending {get;set;}
        public long Vendor=>Slots.Values.Sum(s=>(long)s.Units*s.Price);
        public int Missing=>Used-Slots.Count;
        public bool Complete=>Capacity>0 && Missing==0;
        public bool Confirmed(int id)=>Slots.ContainsKey(id) && !Cached.Contains(id);
        public static string FileName=>Path.Combine(CharacterRoot,"general-storage.json");
        public static string WeaponFile=>Path.Combine(CharacterRoot,"weapon-storage.json");
        public static Storage LoadWeapons()=>Read(WeaponFile);
        public static Storage Load(){
            var current=Read(FileName);
            // Optional local repair for a partial save written by an older build.
            // Never replace a live slot, override history or apply to a newer scan.
            if(current.Missing>0){
                var repair=Read(Path.ChangeExtension(FileName,"recovered.json"));
                if(repair.Seen==current.Seen && repair.Used==current.Used && repair.Capacity==current.Capacity &&
                    current.Slots.All(p=>repair.Slots.TryGetValue(p.Key,out var saved) && saved==p.Value)){
                    foreach(int id in repair.Cached)
                        if(current.Slots.TryAdd(id,repair.Slots[id])){
                            current.Cached.Add(id);
                            if(repair.Manual.Contains(id))current.Manual.Add(id);
                        }
                }
            }
            return current;
        }
        public bool CanRetain(Storage current,Dictionary<int,Stock> observed=null)=>Complete && Manual.Count==0 &&
            (current.Missing>0 || current.Manual.Count>0) &&
            Used==current.Used && Capacity==current.Capacity &&
            (observed??current.Slots).All(p=>current.Manual.Contains(p.Key) || Slots.TryGetValue(p.Key,out var old) && old==p.Value);
        public (Storage saved,bool retain) ForSave(string path,Dictionary<int,Stock> observed,bool protectComplete){
            if(!HistoryPending && !protectComplete)return (this,false);
            var prior=Read(path,recovering:true,strict:protectComplete);
            if(protectComplete && prior.Complete || observed!=null && prior.CanRetain(this,observed))return (prior,true);
            var copy=(Storage)MemberwiseClone();
            copy.History=History.Concat(prior.History).DistinctBy(v=>v.Seen.Date)
                .OrderBy(v=>v.Seen).TakeLast(365).ToList();
            copy.HistoryPending=false;
            return (copy,false);
        }
        static Storage Read(string path,bool recovering=false,bool strict=false){
            try{
                // File.Exists can hide access failures. An estimate retry needs
                // positive evidence that the file is absent or valid and partial.
                if((strict || File.Exists(path)) && new FileInfo(path).Length<4000000){
                    bool weapons=path==WeaponFile;
                    var s=UserData.ReadJson<Storage>(path);
                    if(s is {Capacity:>0,Used:>=0,Slots:not null,History:not null} &&
                        s.Missing>=0 && s.Cached!=null && s.Manual!=null && s.Manual.IsSubsetOf(s.Cached) &&
                        s.Cached.All(s.Slots.ContainsKey) && s.Slots.All(p=>p.Key>=1 && p.Key<=s.GridSize &&
                        p.Value is {Name:not null,Units:>0 and <=9999,Price:>0 and <=10000000} &&
                        (!weapons || p.Value.Units==1)) && s.History.All(v=>v!=null)){
                        // Older files only recorded completed scans in daily history.
                        if(s.FromCompleteScan==null && s.Complete && s.Cached.Count>0)
                            s.FromCompleteScan=s.History.LastOrDefault() is { } last &&
                                last.Used==s.Used && last.Capacity==s.Capacity && last.Vendor==s.Vendor &&
                                last.Seen<=s.Seen;
                        return s;
                    }
                }
                if(strict)throw new InvalidDataException("Cannot verify the saved stash.");
            }catch(FileNotFoundException) when(strict){return new();}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                if(recovering)throw;
                return new(){HistoryPending=true};
            }catch(System.Text.Json.JsonException) when(!strict){}
            return new();
        }
    }
    record Shelf(int Used,int Capacity,Dictionary<int,Stock> Read){
        [System.Text.Json.Serialization.JsonIgnore]
        public int GridSize=>Math.Max(Used,Capacity);
        public int GridLeft {get;init;}=StashGrid.Left;
        public int Titled {get;init;}
        public bool Partial {get;init;}
        public Dictionary<int,Point> Unread {get;}=new();
        // Independent, display-only observations. Never add these to Read
        // or use them to update inventory, counts, history or red alerts.
        [System.Text.Json.Serialization.JsonIgnore]
        public Shelf MarkerNeighbours {get;set;}
        // Only this capture knows the exact row after scrolling. A saved slot
        // number or a neighbour used to anchor a tooltip cannot locate a badge.
        [System.Text.Json.Serialization.JsonIgnore]
        public List<(int Id,Point At)> Visible {get;}=new();
        public void Observe(int id,Point at,Stock item){
            Read[id]=item;
            Visible.Add((id,at));
        }
    }
    sealed partial class StorageScan {
        readonly Dictionary<int,Stock> previous=new();
        Storage resume;
        int resumeRetries;
        // A stored slot is a previous observation, not evidence for the
        // current scan. Require two fresh frames and a distinctive layout.
        bool CanResume(Storage saved,Storage fresh,Shelf page){
            if(saved==null || fresh.Used!=saved.Used || fresh.Capacity!=saved.Capacity ||
                fresh.Slots.Count==0 || saved.Slots.Count==0)return false;
            int matches=0,newIds=0;
            var names=new HashSet<string>();
            var rows=new HashSet<int>();
            foreach(var (id,value) in fresh.Slots){
                if(saved.Manual.Contains(id))continue;
                if(!saved.Slots.TryGetValue(id,out var old)){newIds++;continue;}
                if(old!=value)return false;
                names.Add(value.Name);
                rows.Add((id-1)/Columns);
                matches++;
            }
            if(newIds>saved.Missing || matches<Math.Min(4,saved.Slots.Count-saved.Manual.Count) ||
                names.Count<2 || saved.Used>Columns && rows.Count<2)return false;
            foreach(var (id,value) in page.Read)
                if(!saved.Manual.Contains(id) && saved.Slots.TryGetValue(id,out var prior) && prior!=value)return false;
            return true;
        }
        void Restore(Storage saved,Storage next){
            foreach(var (id,old) in saved.Slots){
                if(next.Slots.ContainsKey(id))continue;
                next.Slots[id]=old;
                if(saved.Manual.Contains(id))next.Manual.Add(id);
                next.Cached.Add(id);
            }
            if(next.Cached.Count>0){
                next.FromCompleteScan=saved.Complete && (saved.Cached.Count==0 || saved.SavedScan);
                ResetReason="resumed matching slots";
            }
        }
        public Storage Current=new();
        Shelf pending,lastVisible;
        public readonly HashSet<int> Unresolved=new();
        // A marker can request an earlier capture, never identify an item.
        // Bound retries even when the tooltip covers all usable neighbours.
        int prioritySlot,priorityReads;
        // The last consumed frame only guides the crop. Both hover and storage
        // must independently confirm the rims before a title can be applied.
        public int HoverLeft(int width)=>width==(Weapons?218:106)?lastVisible?.GridLeft??StashGrid.Left:StashGrid.Left;
        public int MarkedTitle(Entry hover){
            if(Verifying || lastVisible==null || Unresolved.Count==0 ||
               hover is not {slot:-1,count:>0} || hover.item.name==KeyLabel ||
               hover.bounds.Width!=(Weapons?218:106) || hover.bounds.X>=1280)return 0;
            foreach(var (id,p) in lastVisible.Unread){
                if(p.X==hover.bounds.X && Math.Abs(p.Y-hover.bounds.Y)<=1 &&
                   (id!=prioritySlot || priorityReads<2) && Unresolved.Contains(id))return id;
            }
            return 0;
        }
        public void CapturedTitle(int id){
            if(prioritySlot!=id){prioritySlot=id;priorityReads=0;}
            priorityReads++;
        }
        // A visible marker alone says nothing about the unseen pages. Only
        // prompt for manual checks when every remaining slot has a marker.
        public bool ReviewReady=>!Verifying && Unresolved.Count>0 &&
            Unresolved.Count==Current.Missing+Current.Cached.Count &&
            (Current.Cached.Count==0 || Current.Cached.IsSubsetOf(Unresolved));
        public Point[] Markers(Shelf frame){
            var prior=lastVisible;
            // A covered capture can confirm one title, but it does not replace
            // the complete viewport used to confirm the other markers.
            if(frame?.Partial!=true)lastVisible=frame;
            // A cached price contributes to the estimate, not the live scan.
            bool finished=Current.Complete && (Current.Cached.Count==0 || Current.SavedScan);
            if(ResetReason!=null || finished)Unresolved.Clear();
            if(frame==null || Verifying || Current.Capacity==0 || finished)return Array.Empty<Point>();
            if(Unresolved.Count>0)Unresolved.RemoveWhere(Current.Confirmed);
            if(prior==null || !SameHeader(prior,frame))return Array.Empty<Point>();
            var result=new List<Point>();
            foreach(var (id,p) in frame.Unread){
                if(Current.Confirmed(id) || !prior.Unread.TryGetValue(id,out var old) ||
                    old.X!=p.X || Math.Abs(old.Y-p.Y)>1)continue;
                Unresolved.Add(id);
                result.Add(p);
            }
            return result.ToArray();
        }
        (int id,Stock item) isolated;
        static bool SameHeader(Shelf a,Shelf b)=>a.Used==b.Used && a.Capacity==b.Capacity;
        static bool FullPage(Shelf page)=>!page.Partial && page.Read.Count==page.Used &&
            page.Unread.Keys.All(page.Read.ContainsKey);
        // A hidden slot may be the source of a swap. A normal scan gives us
        // row bounds, so identical stacks on other pages are independent.
        bool HiddenCopy(Shelf frame,Stock incoming,bool cachedQuantity=false){
            // Promoting a cached stack can complete the scan. A confirmed source
            // could have moved into it, but a second cached copy is not evidence.
            bool Match(int id)=>!Current.Manual.Contains(id) && !frame.Read.ContainsKey(id) && Current.Slots.GetValueOrDefault(id)==incoming &&
                (!cachedQuantity || Current.Confirmed(id));
            if(frame.Unread.Keys.Any(Match))return true;
            // A covered title supplies only one slot. The anchor row doesn't
            // bound the tooltip or the source. Wait for a normal scan if the
            // replacement could be a move. Cached titles still need correction.
            if(frame.Partial)return (cachedQuantity || Current.Confirmed(frame.Titled)) && Current.Slots.Keys.Any(Match);
            int first=(frame.Read.Keys.Min()-1)/Columns,last=(frame.Read.Keys.Max()-1)/Columns;
            // An unread slot also anchors its row, even if the source rim is missing.
            foreach(int id in frame.Unread.Keys){
                if(id<1 || id>frame.GridSize)continue;
                int row=(id-1)/Columns;
                first=Math.Min(first,row);
                last=Math.Max(last,row);
            }
            for(int id=first*Columns+1;id<=(last+1)*Columns;id++)
                if(Match(id))return true;
            return false;
        }
        // A straight swap explains the return quantity. Do not send the player
        // to a third page that happens to contain another copy of that stack.
        readonly Dictionary<int,(int target,Stock prior)> possibleReturns=new();
        // A matching stack on another page could have moved. A visible match
        // or several identical stacks do not identify a unique source.
        int RemoteSource(Shelf frame,Stock incoming){
            int source=0;
            foreach(var (id,item) in Current.Slots){
                if(item!=incoming || Current.Manual.Contains(id))continue;
                if(source!=0 || frame.Read.ContainsKey(id))return 0;
                source=id;
            }
            return source;
        }
        public string ResetReason {get;private set;}
        // Require independent evidence for a new layout. No overlap is normal
        // after a fast scroll. A lone contradictory icon isn't a reorder.
        public bool Merge(Shelf frame){
            ResetReason=null;
            if(frame.Partial && frame.Titled==0)return false;
            if(frame.Capacity<=0 || frame.Used<0 || frame.Read.Count>frame.Used ||
                frame.Read.Any(p=>Weapons && p.Value.Units!=1 || p.Key<1 || p.Key>frame.GridSize || p.Value.Units<=0))return false;
            bool header=Current.Capacity!=frame.Capacity || Current.Used!=frame.Used;
            bool repeated=pending!=null && SameHeader(pending,frame);
            bool hiddenQuantitySwap=false;
            HashSet<string> unsettledQuantities=null;
            int changes=0,confirmed=0,newIds=0,anchors=0;
            (int id,Stock item) mismatch=default;
            foreach(var (id,value) in frame.Read){
                if(Current.Manual.Contains(id)){
                    // A correction cannot anchor a layout. Its replacement can still
                    // duplicate a confirmed stack that moved under a tooltip.
                    if(!header && HiddenCopy(frame,value,cachedQuantity:true)){
                        hiddenQuantitySwap=true;
                        previous.Remove(id);
                    }
                    if(!header && previous.GetValueOrDefault(id)!=value)
                        (unsettledQuantities??=new()).Add(value.Name);
                    continue;
                }
                if(!Current.Slots.TryGetValue(id,out var old)){newIds++;continue;}
                if(old.Name==value.Name){
                    if(old==value)anchors++;
                    else if(!header && old.Units!=value.Units &&
                        HiddenCopy(frame,value,cachedQuantity:Current.Cached.Contains(id)))hiddenQuantitySwap=true;
                    // Confirm both ends of a swap together. A 15 reverting to its
                    // saved 3 is still unstable if the preceding scan read 15.
                    // A first read matching a saved stack is not a change to its neighbours.
                    if(!header && previous.GetValueOrDefault(id,old)!=value)
                        (unsettledQuantities??=new()).Add(value.Name);
                    continue;
                }
                mismatch=(id,value);
                changes++;
                if(repeated && pending.Read.TryGetValue(id,out var seen) && seen==value)confirmed++;
            }
            bool excess=newIds>Current.Missing;
            bool reset=header || changes>=2 || excess;
            // An isolated replacement needs a stable neighbour or a one-slot stash.
            bool local=changes==1 && !reset && (anchors>0 || frame.Used==1 || frame.Titled==mismatch.id);
            // A confirmed reset drops the hidden source along with the old layout.
            // Only in-place edits risk counting it twice.
            if(!reset && (hiddenQuantitySwap || local && HiddenCopy(frame,mismatch.item))){
                isolated=default;
                pending=frame;
                return false;
            }
            bool replace=local && mismatch==isolated;
            isolated=local?mismatch:default;
            if(reset){
                bool displaced=excess && newIds>=2 && repeated && frame.Read.Count(p=>
                    !Current.Slots.ContainsKey(p.Key) && pending.Read.TryGetValue(p.Key,out var v) && v==p.Value)>=2;
                // A single displaced stack needs two matching views of every occupied slot.
                if(excess && newIds==1 && repeated && FullPage(frame) && FullPage(pending) &&
                    frame.Read.All(p=>pending.Read.TryGetValue(p.Key,out var prior) && prior==p.Value))
                    displaced=true;
                if(!repeated || !(header || confirmed>=2 || displaced)){
                    pending=frame;
                    return false;
                }
                if(Current.Capacity>0)ResetReason=header?"occupancy":confirmed>=2?"multiple replacements":"displaced slots";
                previous.Clear();
                possibleReturns.Clear();
                foreach(var p in pending.Read)previous[p.Key]=p.Value;
            }
            pending=null;
            var additions=new List<KeyValuePair<int,Stock>>();
            foreach(var p in frame.Read){
                bool again=previous.TryGetValue(p.Key,out var seen) && seen==p.Value;
                previous[p.Key]=p.Value;
                if(!again)continue;
                if(!reset && Current.Manual.Contains(p.Key) && unsettledQuantities?.Contains(p.Value.Name)==true)continue;
                if(!reset && !Current.Manual.Contains(p.Key) && Current.Slots.TryGetValue(p.Key,out var old)){
                    if(old==p.Value && !Current.Cached.Contains(p.Key))continue;
                    if(old.Name!=p.Value.Name && !replace)continue;
                    // A changing neighbour may have scrolled off the page after one
                    // observation. Its last reading is still evidence against the saved total.
                    if(old==p.Value && previous.Any(t=>t.Value.Name==old.Name && !frame.Read.ContainsKey(t.Key) &&
                        !Current.Manual.Contains(t.Key) && Current.Slots.TryGetValue(t.Key,out var saved) && saved.Name==old.Name && saved.Units!=t.Value.Units))
                        continue;
                    // Clearing the last cached source also publishes the daily total.
                    // A third stack of the same item may still be moving on this page.
                    if(old.Name==p.Value.Name && unsettledQuantities?.Contains(old.Name)==true &&
                       (old.Units!=p.Value.Units || Current.Cached.Contains(p.Key)))continue;
                }
                additions.Add(p);
            }
            if(!reset && additions.Count==0)return false;
            var next=new Storage{Capacity=frame.Capacity,Used=frame.Used,Seen=DateTime.Now};
            if(!reset){
                next.Slots=new(Current.Slots);
                next.Cached=new(Current.Cached);
                next.Manual=new(Current.Manual);
                next.FromCompleteScan=Current.SavedScan;
            }
            // A promoted estimate can expose a move before the old slot has
            // enough independent evidence to accept its new name. Never publish
            // the old source and the new destination as two confirmed stacks.
            if(!reset && changes==1 && !replace && additions.Any(p=>Current.Manual.Contains(p.Key) &&
                p.Value.Name==Current.Slots[mismatch.id].Name)){
                next.Cached.Add(mismatch.id);
                next.FromCompleteScan=false;
                previous.Remove(mismatch.id);
            }
            foreach(var p in additions){
                if(next.FromCompleteScan==true && (!Current.Slots.TryGetValue(p.Key,out var prior) || prior!=p.Value))
                    next.FromCompleteScan=false;
                possibleReturns.Remove(p.Key,out var move);
                bool manual=Current.Manual.Contains(p.Key);
                if(!reset && Current.Slots.TryGetValue(p.Key,out var old) &&
                    (manual || old.Name==p.Value.Name && old.Units!=p.Value.Units &&
                    !(move.prior==p.Value && Current.Slots.GetValueOrDefault(move.target)==old))){
                    int source=RemoteSource(frame,p.Value);
                    if(source!=0){
                        // Keep the estimate but require two new reads before publishing history.
                        next.Cached.Add(source);
                        next.FromCompleteScan=false;
                        previous.Remove(source);
                        if(!manual)possibleReturns[source]=(p.Key,old);
                    }
                }
                next.Slots[p.Key]=p.Value;
                next.Cached.Remove(p.Key);
                next.Manual.Remove(p.Key);
            }
            if(resume!=null && reset){
                // The first capture after a tab switch may only contain a few icons.
                // Keep the save intact until two populated pages agree. Bound the
                // wait for non-distinctive layouts and never relax CanResume.
                if(CanResume(resume,next,frame))Restore(resume,next);
                else if(header && next.Used>0 && resume.Capacity==next.Capacity &&
                    resume.Used==next.Used && resume.Slots.Count>next.Slots.Count &&
                    next.Slots.All(p=>resume.Manual.Contains(p.Key) || !resume.Slots.TryGetValue(p.Key,out var old) || old==p.Value) &&
                    resumeRetries++<3){
                    pending=frame;
                    return false;
                }
                resume=null;
            }
            Current=next;
            return true;
        }
        public bool Verifying=>pending!=null;

        public string Blocked {get;private set;}
        public string CapacitySource {get;private set;}
        // Only a numeric badge can use a different local language. Item titles
        // still need English. Resolve the optional Windows engine once per scan.
        readonly Lazy<OcrEngine> badgeEngine=new(FindBadgeEngine);
        static bool MissingOcr(Exception e)=>e is System.Runtime.InteropServices.COMException
            or ArgumentException or InvalidOperationException or UnauthorizedAccessException or NotSupportedException;
        internal static IEnumerable<Language> LocalBadgeLanguages(IEnumerable<Language> installed)=>
            installed.Where(l=>!l.LanguageTag.Equals("en-US",StringComparison.OrdinalIgnoreCase) &&
                l.Script is "Latn" or "Cyrl" or "Grek" or "Hans" or "Hant" or "Jpan" or "Kore")
                .OrderBy(l=>l.Script!="Latn");
        static OcrEngine FindBadgeEngine(){
            static OcrEngine Try(Language language){
                try{return OcrEngine.TryCreateFromLanguage(language);}
                catch(Exception e) when(MissingOcr(e)){return null;}
            }
            try{
                var english=Try(new Language("en-US"));
                if(english!=null)return english;
                foreach(var language in LocalBadgeLanguages(OcrEngine.AvailableRecognizerLanguages))
                    if(Try(language) is OcrEngine local)return local;
            }catch(Exception e) when(MissingOcr(e)){}
            return null;
        }
        internal static (int used,int capacity) ParseBadge(string value){
            static bool Digits(string s)=>s.Length is >=1 and <=3 && (s.Length==1 || s[0]!='0') &&
                s.All(char.IsAsciiDigit);
            var words=value.Replace(" ","").Replace("\u00a0","").Replace("\u202f","").Split('/');
            if(words.Length!=2 || !Digits(words[0]) || !Digits(words[1]))return default;
            int used=int.Parse(words[0]),cap=int.Parse(words[1]);
            return cap>0?(used,cap):default;
        }
        byte[] last,badgePixels,ocrPixels;
        (int used,int capacity) text;
        // The badge grows leftwards in nine-pixel steps. Only trim a dark
        // exterior when both blank margins confirm the same edge.
        internal static int BadgeStart(byte[] sample){
            int Edge(int row){
                int offset=row*100,white=sample[offset+82];
                if(white<160 || sample[offset+8]>=100)return 8;
                for(int x=9;x<=46;x++){
                    if(Math.Abs(sample[offset+x]-white)>12)continue;
                    if(Math.Abs(sample[offset+x+1]-white)<=12 && Math.Abs(sample[offset+x+2]-white)<=12)return x;
                }
                return 8;
            }
            int top=Edge(10),bottom=Edge(37);
            if(Math.Abs(top-bottom)>1)return 8;
            int start=Math.Min(top,bottom);
            if(start<16 || Math.Abs((start-8+4)%9-4)>1)return 8;
            // A covered margin above a real digit must not crop the digit away.
            for(int x=8;x<start-4;x++)
                if(sample[10*100+x]>=100 || sample[37*100+x]>=100)return 8;
            return start;
        }
        (int used,int capacity) Capacity(Bitmap b){
            // The dark digits sit inside the white capacity badge, above the grid.
            const int w=300,h=132;
            // Compare at source size. Only a changed, unrecognized badge needs the 3x OCR image.
            var sample=badgePixels??=new byte[100*44];
            int changes=0;
            for(int y=0;y<44;y++)for(int x=0;x<100;x++){
                int pos=y*100+x;
                byte shade=(byte)(x<8 || x>91 || y<7 || y>37?255:G(b,1038+x,200+y));
                if(last!=null && (last[pos]<125)!=(shade<125))changes++;
                sample[pos]=shade;
            }
            if(last!=null && changes<5)return text;
            var digits=StorageBadge.Read(b);
            if(digits.capacity!=0){
                CapacitySource="digits";
                (last,badgePixels)=(sample,last);
                return text=digits;
            }
            var engine=badgeEngine.Value;
            CapacitySource=engine==null?"OCR unavailable":"Windows OCR "+engine.RecognizerLanguage.LanguageTag;
            if(engine==null)return default;
            var bytes=ocrPixels??=new byte[w*h];
            int start=BadgeStart(sample);
            int white=sample[10*100+82];
            for(int y=0;y<44;y++)for(int x=0;x<100;x++){
                int pos=3*(y*w+x);
                byte pixel=x<start?(byte)255:sample[y*100+x];
                if(start>8)pixel=(byte)(pixel*2<white?0:255);
                for(int j=0;j<3;j++)Array.Fill(bytes,pixel,pos+j*w,3);
            }
            using var image=new SoftwareBitmap(BitmapPixelFormat.Gray8,w,h);
            (int used,int capacity) ReadBadge(){
                try{
                    image.CopyFromBuffer(bytes.AsBuffer());
                    return ParseBadge(engine.RecognizeAsync(image).AsTask().GetAwaiter().GetResult().Text);
                }catch(Exception e) when(MissingOcr(e)){
                    CapacitySource="OCR unavailable";
                    return default;
                }
            }
            var result=ReadBadge();
            // Resampling can erase the slash or a digit. Retry only invalid scaled reads.
            if(start==8 && result.capacity==0 && CapacitySource!="OCR unavailable" && ScaledInput(b)){
                for(int i=0;i<bytes.Length;i++)bytes[i]=bytes[i]<160?(byte)0:(byte)255;
                result=ReadBadge();
            }
            if(result.capacity==0)return default;
            (last,badgePixels)=(sample,last);
            return text=result;
        }
        // A tooltip can hide half the artwork while leaving a high combined
        // edge score. Verify both rims independently against the outer gap.
        public static bool StorageRims(Bitmap b,int x,int y){
            int top=0,bottom=0,below=Math.Min(y+108,b.Height-1);
            for(int i=x+10;i<x+98;i+=9){
                if(G(b,i,y)>G(b,i,y-3)+12)top++;
                if(G(b,i,y+105)>G(b,i,below)+12)bottom++;
            }
            return top>=4 && bottom>=4;
        }
        // A 106px slot may end exactly at the viewport boundary. StorageRims
        // still needs a separate sample below it, even on a truncated capture.
        static int LastSlotTop(Bitmap b,int height)=>Math.Min(275+height,b.Height-1)-106;
        // A right-side tooltip can cover the thumb. In that case recover only
        // the titled slot, never a page of guessed positions. Match neighbours
        // at their observed relative positions against one unique storage row.
        Shelf ResolveCovered(Bitmap b,int used,int capacity,int height,Entry verified){
            if(Current.Capacity!=capacity || Current.Used!=used || Verifying)return null;
            var slot=verified?.bounds??Rectangle.Empty;
            int x=slot.X,y=slot.Y,lastTop=LastSlotTop(b,height);
            int anchor=y>=275 && y<=lastTop?y:lastVisible?.Unread.Values.FirstOrDefault().Y??275;
            int origin=StashGrid.Left+GridOffset(b,106,275+Math.Max(0,anchor-275)%112,lastTop);
            bool Aligned(int left)=>left>=origin && left<=origin+9*112 && (left-origin)%112==0;
            bool titled=verified is {slot:-1,count:>0} && verified.item.name!=KeyLabel &&
                slot.Width==106 && Aligned(x) && y>=275 && y<=lastTop &&
                StorageRims(b,x,y) && HighlightRim(b,x,y) &&
                KeyCore(IconFeatures(b,x,y,false),verified.item)>.72;
            // While OCR is pending, use the previous grid only as a hypothesis.
            // The same unique neighbourhood check must still locate it.
            if(!titled){
                if(lastVisible==null || lastVisible.Unread.Count==0 || Unresolved.Count==0)return null;
                var point=lastVisible.Unread.First().Value;
                x=point.X;y=point.Y;
                if(!Aligned(x))return null;
            }
            var neighbours=new Dictionary<int,Stock>();
            for(int dy=-10;dy<=10;dy++){
                int top=y+112*dy;
                if(top<275 || top>lastTop)continue;
                for(int c=0;c<10;c++){
                    int left=origin+112*c;
                    if(left==x && dy==0 || !StorageRims(b,left,top))continue;
                    var e=HubItem(b,new(left,top,106,106),-1,new(left+53,top+53),null,top,left);
                    if(e==null || e.item.name==KeyLabel || sharedArt.ContainsKey(e.item) || e.item.skin)continue;
                    neighbours[dy*10+c]=new(e.item.name,e.count,e.item.UnitPrice);
                }
            }
            int id=AnchorSlot(Current,neighbours,(x-origin)/112);
            if(id==0)return null;
            var result=new Shelf(used,capacity,new()){GridLeft=origin,Partial=true,Titled=titled?id:0};
            if(titled){
                result.Observe(id,slot.Location,new(verified.item.name,verified.count,verified.item.UnitPrice));
                result.Unread[id]=slot.Location;
            }
            // These cells passed both rims and an independent icon read in
            // this capture. Only a unique anchor can map them back to ids.
            result.MarkerNeighbours=new(used,capacity,new()){Partial=true,GridLeft=origin};
            int start=id-(x-origin)/112;
            foreach(var (offset,item) in neighbours){
                int col=(start+offset-1)%10;
                result.MarkerNeighbours.Observe(start+offset,new(origin+col*112,y+(offset-col)/10*112),item);
            }
            if(lastVisible==null || !SameHeader(lastVisible,result))return result;
            foreach(var (other,p) in lastVisible.Unread){
                if(Current.Confirmed(other) || !Unresolved.Contains(other))continue;
                int projected=y+112*((other-1)/10-(id-1)/10);
                if(p.X!=origin+112*((other-1)%10) || Math.Abs(projected-p.Y)>1 || p.Y>lastTop)continue;
                // Don't draw through a tooltip or over a newly empty cell.
                if(StorageRims(b,p.X,p.Y) && !EmptyCorners(b,p.X,p.Y,106) && Filled(b,p.X,p.Y,106))
                    result.Unread[other]=p;
            }
            return result;
        }
        public static int AnchorSlot(Storage current,Dictionary<int,Stock> neighbours,int col){
            int result=0;
            for(int start=1;start+col<=current.GridSize;start+=10){
                int matches=0,firstRow=int.MinValue;
                string firstName=null;
                bool vertical=false,varied=false;
                foreach(var (offset,item) in neighbours){
                    int id=start+offset;
                    if(id<1 || id>current.GridSize){matches=0;break;}
                    if(current.Manual.Contains(id) || !current.Slots.TryGetValue(id,out var old))continue;
                    if(item!=old){matches=0;break;}
                    firstName??=item.Name;
                    if(matches++==0)firstRow=(id-1)/10;
                    vertical|=firstRow!=(id-1)/10;
                    varied|=firstName!=item.Name;
                }
                if(matches<4 || !vertical || !varied)continue;
                if(result!=0)return 0;
                result=start+col;
            }
            return result;
        }
        // At small scales the default threshold can erase the lower half of a digit.
        // Require an empty tens cell and a consistent nontrivial digit across four levels.
        static int ThinStack(Bitmap b,int x,int y){
            Span<byte> ink=stackalloc byte[26*23];
            for(int i=0;i<26;i++)
                for(int j=0;j<23;j++){
                    int c=Pixel(b,x+i,y+j);
                    int v=Math.Min(c&255,Math.Min(c>>8&255,c>>16&255));
                    if(i<11 && v>90)return -1;
                    ink[i*23+j]=(byte)v;
                }
            int n=ReadAmount(b,x,y,false,100,ink);
            if(n is <2 or >9)return -1;
            for(int threshold=110;threshold<=130;threshold+=10)
                if(ReadAmount(b,x,y,false,threshold,ink)!=n)return -1;
            return n;
        }

        // Small scroll and zoom changes affect the bright cartridge more than the digit.
        // Never infer a stack from the trailing digit alone, or from the bag's capacity.
        static Entry RecoverStashItem(Bitmap b,int x,int y,float[] features,float[] scores){
            var bounds=new Rectangle(x,y,106,106);
            if(b.Tag is Size size && DisplayScale(size)<=.67f){
                var item=Identify(b,x,y,features,highlighted:HighlightRim(b,x,y),scores:scores);
                if(item?.name=="Heavy Ammunition"){
                    int n=HoverAmount(b,x+74,y+77);
                    if(n is >0 and <10 && CartridgeCount(b,x+73,y+77)==n && CartridgeCount(b,x+72,y+77)==n)
                        return new Entry{item=item,count=n,bounds=bounds};
                    return null;
                }
                if(item is {max:>1,price:>0} && HoverAmount(b,x+74,y+77)<1){
                    int n=ThinStack(b,x+74,y+77);
                    if(n>1 && n<=item.max)return new Entry{item=item,count=n,bounds=bounds};
                }
            }
            // The capacity emblem provides evidence independent of the icon. Compare
            // the central artwork without the bright emblem, pips and quantity.
            if(!RarityPips(b,x,y,true) || VisibleBagSize(b,bounds)<=0)return null;
            Product winner=null;
            double best=0,next=0;
            foreach(var p in iconProducts){
                double score=KeyCore(features,p);
                if(score>best){next=best;best=score;winner=p;}
                else if(score>next)next=score;
            }
            return winner is {max:1,skin:false,price:>0} && best>.90 && best-next>.08
                ?new Entry{item=winner,count=1,bounds=bounds}:null;
        }

        // Infer the centre from both ends of a continuous thumb. The median of
        // all bright pixels moves by half an occlusion, enough to skip a row.
        static bool TryStorageScroll(Bitmap b,int edge,int height,int rows,out int scroll){
            scroll=0;
            int travel=rows*112-height;
            if(travel<=0)return true;
            double length=(height-6d)*(height+32)/(rows*112);
            double track=height-6-length;
            if(track<=0)return false;
            // Keep the uncertainty well below half a slot before lattice fitting.
            double tolerance=Math.Clamp(24*track/travel,6,16);
            Span<(int Top,int Bottom)> tips=stackalloc (int,int)[11];
            tips.Clear();
            int confirmed=-1;
            for(int probe=0;probe<=10;probe++){
                int x=1199+((probe&1)==0?probe/2:-(probe+1)/2);
                if(x+5>=b.Width)continue;
                int tip=-1;
                int first=-1,last=-1,lit=0;
                // The pointer can cover a short stretch between two visible ends.
                int gap=Math.Min(32,(int)(length*.07));
                for(int y=275;y<=edge;y++){
                    if(y<edge && G(b,x,y)>Math.Max(G(b,x-5,y),G(b,x+5,y))+30){
                        if(first<0)first=y;
                        last=y;
                        lit++;
                    }else if(first>=0 && (y==edge || y-last>gap || (lit<6 && y-last>3))){
                        int span=last-first+1;
                        if(Math.Abs(span-length)<=tolerance && lit>=span*.92){
                            double fraction=((first+last+1-length)*.5-278)/track;
                            scroll=(int)Math.Round(travel*Math.Clamp(fraction,0,1));
                            return true;
                        }
                        // A pointer just below the top can leave only 3-5 bright pixels.
                        // Preserve the short tip only if two nearby columns agree on
                        // both ends, with the original gap, length and coverage limits.
                        if(tip>=0 && first-tip<=gap+3 && lit>=span*.98 &&
                            Math.Abs(last-tip+1-length)<=tolerance && lit+3>=(last-tip+1)*.92){
                            // Probes alternate sides. Compare physical neighbours,
                            // even when an intervening probe matched the other side.
                            int column=x-1194;
                            for(int i=Math.Max(0,column-2);i<=Math.Min(tips.Length-1,column+2);i++)
                                if(i!=column && Math.Abs(tip-tips[i].Top)<=1 && Math.Abs(last-tips[i].Bottom)<=1)
                                    confirmed=tip+last+1;
                            tips[column]=(tip,last);
                        }
                        if(span==lit && lit is >=3 and <6)tip=first;
                        first=-1;
                        lit=0;
                    }
                }
            }
            if(confirmed>=0){
                double fraction=((confirmed-length)*.5-278)/track;
                scroll=(int)Math.Round(travel*Math.Clamp(fraction,0,1));
                return true;
            }
            return false;
        }

        // CaptureRegion already normalizes display scale. Correct only a small
        // residual translation, with independent support from both sides of
        // multiple slots. Keep the nominal origin on sparse or ambiguous pages.
        internal static int GridOffset(Bitmap b,int width,int first,int last){
            const int radius=10;
            if(first<275 || first+224>last || last+105>=b.Height || b.Width<1194)return 0;
            int columns=width==106?10:5;
            int Support(int dx){
                int votes=0,score=0;
                for(int col=0;col<columns;col++){
                    int x=67+dx+col*(width+6),right=x+width-1;
                    int rows=0,total=0;
                    // A tooltip can obscure several adjacent columns in the top half.
                    for(int y=first;y<=last;y+=112){
                        int pairs=0;
                        for(int j=y+15;j<y+96;j+=20){
                            int contrast=Math.Min(G(b,x,j)-G(b,x-3,j),G(b,right,j)-G(b,right+3,j));
                            if(contrast<=18)continue;
                            pairs++;
                            total+=Math.Min(contrast,100);
                        }
                        if(pairs>=3)rows++;
                    }
                    if(rows>=3){votes++;score+=total;}
                }
                return votes*5>=columns*3?score:0;
            }
            if(Support(0)>0)return 0;
            int offset=0,best=0,next=0;
            for(int d=-radius;d<=radius;d++){
                if(d==0)continue;
                int score=Support(d);
                if(score>best){next=best;best=score;offset=d;}
                else next=Math.Max(next,score);
            }
            if(best<next*1.25)return 0;
            return offset;
        }

        // Never number rows from the cursor. Anchor to the scrollbar, then refine
        // each projected row against the visible pair of horizontal slot edges.
        int Columns=>Weapons?5:10;
        readonly float[][] features=new float[10][], rankings=new float[10][];
        public bool CoveredViewport {get;private set;}
        // The small gold diamond and blade detail disambiguate a legendary
        // Zweihander from the Rapier without relaxing other icon thresholds.
        static Product WeaponEvidence(Bitmap b,int x,int y,float[] features,float[] scores,Entry title,out bool titled){
            titled=false;
            float best=scores.Max();
            if(best<.70f)return null;
            int index=Array.IndexOf(scores,best)/3;
            var item=iconProducts[index];
            if(item.max!=1 || !ReviewProduct(item) || sharedArt.ContainsKey(item))return null;
            // A title from a different slot or an earlier hover cannot supply
            // an item by itself. Recheck the highlighted art in this capture.
            if(title is {slot:-1,count:1} && title.bounds.Size==new Size(218,106) &&
               title.bounds.X==x && Math.Abs(title.bounds.Y-y)<=1 && HighlightRim(b,x,y)){
                if(title.item!=item || KeyCore(features,item)<=.80)return null;
                titled=true;
                return item;
            }
            if(item.name!="Zweihander" || best<.76f)return null;
            int gold=0;
            for(int j=13;j<=23;j++)
                for(int i=14;i<=20;i++){
                    var c=Color.FromArgb(Pixel(b,x+i,y+j));
                    if(c.R>=175 && c.R-c.G>=18 && c.G-c.B>=15)gold++;
                }
            if(gold<16)return null;
            float next=0;
            Product rival=null;
            for(int i=0;i<iconProducts.Length;i++){
                if(i==index)continue;
                float score=Math.Max(scores[3*i],Math.Max(scores[3*i+1],scores[3*i+2]));
                if(score>next){next=score;rival=iconProducts[i];}
            }
            if(rival?.name!="Rapier" || best-next<.015f)return null;
            var blade=WideStrip(features,item);
            var other=WideStrip(features,rival);
            return blade.shape>.80 && blade.detail>.58 && blade.shape-other.shape>.015 &&
                blade.detail-other.detail>.08 ? item : null;
        }
        Shelf Read(Bitmap b,int height,Entry verified){
            CoveredViewport=false;
            Blocked="Check storage tab";
            int width=Weapons?218:106,columns=Columns;
            if(StashWidth(b,50,201)!=width)return null;
            Blocked="Check capacity badge";
            var (used,capacity)=Capacity(b);
            if(capacity==0)return null;
            Blocked="Uncover scrollbar";
            if(used==0)return new(0,capacity,new());
            int gridSize=Math.Max(used,capacity);
            int rows=(gridSize+columns-1)/columns;
            int edge=Math.Min(b.Height,275+height),lastTop=LastSlotTop(b,height);
            if(!TryStorageScroll(b,edge,height,rows,out int scroll)){
                CoveredViewport=used==Current.Used && capacity==Current.Capacity;
                return Weapons?null:ResolveCovered(b,used,capacity,height,verified);
            }
            // Estimate a common lattice from interior rows before reading edge slots.
            // A clipped bag can otherwise resemble a different item one row up.
            int shift=0,strongest=0;
            for(int d=-44;d<=44;d++){
                int score=0;
                for(int y=275+112-scroll%112+d;y+105<edge-40;y+=224){
                    if(y<275)continue;
                    for(int x=85;x<1160;x+=56)
                        score+=Math.Clamp(G(b,x,y)-G(b,x,y+5),-30,65)+Math.Clamp(G(b,x,y+105)-G(b,x,y+100),-30,65);
                }
                if(score>strongest){strongest=score;shift=d;}
            }
            Blocked="Pause scrolling";
            if(strongest<600 && rows>2 && used>0)return null;
            scroll-=shift;
            int first=275+(112-scroll%112)%112;
            int left=67+GridOffset(b,width,first,lastTop);
            var read=new Dictionary<int,Stock>();
            var frame=new Shelf(used,capacity,read){GridLeft=left};
            Span<byte> ink=stackalloc byte[26*23];
            Span<(int id,int x,int row,int index)> slots=stackalloc (int,int,int,int)[10];
            for(int r=Math.Max(0,scroll/112);r<rows && r*112-scroll<height-70;r++){
                int guess=275+r*112-scroll,valid=0,filled=0;
                for(int col=0;col<columns;col++){
                    int id=r*columns+col+1,x=left+col*(width+6);
                    if(id>gridSize)break;
                    int best=160,row=-1;
                    for(int y=Math.Max(275,guess-2);y<=Math.Min(guess+2,lastTop);y++){
                        int score=0;
                        for(int i=x+10;i<x+98;i+=9)
                            score+=Math.Min(70,G(b,i,y)-G(b,i,y+5))+Math.Min(70,G(b,i,y+105)-G(b,i,y+100));
                        if(score>best){best=score;row=y;}
                    }
                    if(row<0 || !StorageRims(b,x,row))continue;
                    if(Weapons && (!StorageRims(b,x+112,row) || !WideSlot(b,x,row)))continue;
                    int index=-1;
                    if(HubFilled(b,x,row,width)){
                        index=filled++;
                        IconFeatures(b,x,row,Weapons,features[index]??=new float[400]);
                        rankings[index]??=Batch.ResultBuffer();
                    }
                    slots[valid++]=(id,x,row,index);
                }
                Batch.Project(features,rankings,filled);
                foreach(var (id,x,row,index) in slots[..valid]){
                    var entry=index<0?null:ReadHubItem(b,x,row,new(x,row,width,106),-1,null,row,default,
                        Weapons,features[index],rankings[index]);
                    if(Weapons){
                        // The digits in the lower right are ammo, never a stack quantity.
                        var weapon=entry?.item;
                        if(weapon==null && index>=0){
                            weapon=WeaponEvidence(b,x,row,features[index],rankings[index],verified,out bool titled);
                            if(titled)frame=frame with {Titled=id};
                        }
                        if(weapon!=null && !sharedArt.ContainsKey(weapon))frame.Observe(id,new(x,row),new(weapon.name,1,weapon.UnitPrice));
                        else if(!EmptyCorners(b,x,row,width) && Filled(b,x,row,width))
                            frame.Unread[id]=new Point(x,row);
                        continue;
                    }
                    // A shared icon needs an exact tooltip title from this hover and
                    // matching artwork at the same position in the captured frame.
                    if(verified is {slot:-1,count:>0} && verified.bounds.Left==x &&
                        Math.Abs(verified.bounds.Top-row)<=1 && verified.item.name!=KeyLabel &&
                        HighlightRim(b,x,row) && KeyCore(IconFeatures(b,x,row,false),verified.item)>.72){
                        frame.Observe(id,new(x,row),new(verified.item.name,verified.count,verified.item.UnitPrice));
                        frame=frame with {Titled=id};
                        frame.Unread[id]=new Point(x,row);
                        continue;
                    }
                    if(entry==null && index>=0)entry=RecoverStashItem(b,x,row,features[index],rankings[index]);
                    if(entry==null || entry.item.name==KeyLabel || sharedArt.ContainsKey(entry.item) ||
                        entry.item.skin || entry.item.name.Contains(" Recipe - ")){
                        if(Edge(b,x,row,106)>=(ScaledInput(b)?11:18) && !EmptyCorners(b,x,row,106) &&
                            Filled(b,x,row,106))frame.Unread[id]=new Point(x,row);
                        continue;
                    }
                    int count=entry.count;
                    if(entry.item.max>=10 && count<10){
                        // Compression can erase a narrow leading digit at the default threshold.
                        for(int i=0;i<26;i++)for(int j=0;j<23;j++){
                            int c=Pixel(b,x+74+i,row+77+j);
                            ink[i*23+j]=(byte)Math.Min(c&255,Math.Min((c>>8)&255,(c>>16)&255));
                        }
                        int n=ReadAmount(b,x+74,row+77,false,120,ink);
                        if(n>=10 && n%10==count && n<=entry.item.max &&
                            ReadAmount(b,x+74,row+77,false,110,ink)==n &&
                            ReadAmount(b,x+74,row+77,false,130,ink)==n)count=n;
                    }
                    frame.Observe(id,new(x,row),new(entry.item.name,count,entry.item.UnitPrice));
                }
            }
            Blocked=null;
            return frame;
        }
        int[] buffer;
        public bool Weapons {get;}
        public StorageScan(int[] pixels=null,Storage saved=null,bool weapons=false){buffer=pixels;resume=saved;Weapons=weapons;}
        public Shelf Analyze(Bitmap b,bool tall,Entry verified=null){
            // Offline inputs are normalized crops. Live tall viewports use AnalyzeBuffer directly.
            if(b.Width>2560 || b.Height>1440){
                Blocked="Expected normalized storage image";
                return null;
            }
            // Pixel() already has a thread-private 2560-stride fast path.
            var bits=b.LockBits(new Rectangle(0,0,b.Width,b.Height),System.Drawing.Imaging.ImageLockMode.ReadOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try{
                int length=checked(2560*Math.Max(1440,bits.Height));
                if(buffer==null || buffer.Length<length)buffer=new int[length];
                for(int y=200;y<bits.Height;y++)
                    System.Runtime.InteropServices.Marshal.Copy(bits.Scan0+y*bits.Stride,buffer,2560*y,bits.Width);
            }finally{b.UnlockBits(bits);}
            return AnalyzeBuffer(b,b.Tag is Size size?StorageViewport(size):tall?1176:1016,verified);
        }
        public Shelf AnalyzeBuffer(Bitmap b,int height,Entry verified=null){
            scanPixels=buffer;
            cachedFrame=b;
            try{return Read(b,height,verified);}
            finally{cachedFrame=null;scanPixels=null;}
        }
    }
}
