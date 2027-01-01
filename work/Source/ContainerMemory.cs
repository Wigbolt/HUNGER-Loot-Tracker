// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot
{
    // Display confirmation only. No screenshots, inferred pickups or inventory state.
    sealed class ContainerMemory
    {
        // Keep catalog reference identity. Only the anonymous estimate is
        // reconstructed per scan, and a changed valuation must not be reused.
        static (Product catalog,int? estimate) Identity(Product product) =>
            product?.name==KeyLabel ? (null,product.price) : (product,null);
        static bool SameProduct(Product a,Product b) => a==b ||
            (a?.name==KeyLabel && Identity(a)==Identity(b));

        readonly record struct Slot(int X,int Y,int Width,int Offset,string Name,int Qty)
        {
            public Slot(TagPrice tag):this(tag.x,tag.y,tag.width,tag.panelOffset,tag.product.name,tag.qty) {}
        }
        readonly HashSet<Slot> previous=new();
        readonly Dictionary<Slot,long> recent=new();
        readonly List<Slot> expired=new();
        int origin;
        long last;
        public bool SingleRepeated { get; private set; }

        public void Clear()
        {
            lastGrid=null;
            tray=null;
            trayPending=false;
            lastHighlight=null;
            wideRead=null;
            wideMiss=false;
            reflow=null;
            interrupted=null;
            references.Clear();
            visible.Clear();
            displayTop=0;
            previous.Clear();
            recent.Clear();
            expired.Clear();
            origin=0;
            last=0;
            SingleRepeated=false;
        }

        // A 112 px wrap changes which row is fully visible. Resolve the actual
        // direction from matching items in the same columns, including large jumps.
        int Motion(List<TagPrice> tags,int top)
        {
            if(origin<=0 || top<=0 || origin==top)return 0;
            Span<int> votes=stackalloc int[9];
            votes.Clear();
            foreach(var t in tags) {
                if(t.qty<=0 || t.held)continue;
                foreach(var p in previous) {
                    if(t.x!=p.X || t.width!=p.Width || t.panelOffset!=p.Offset ||
                       t.product.name!=p.Name || t.qty!=p.Qty)continue;
                    int d=t.y-p.Y-(top-origin);
                    if(d%112==0 && Math.Abs(d)<=448)votes[4+d/112]++;
                }
            }
            int best=1,shift=0;
            for(int i=0;i<votes.Length;i++) {
                if(votes[i]>best) { best=votes[i]; shift=top-origin+112*(i-4); }
                else if(votes[i]==best)shift=0;
            }
            return shift;
        }

        // A pickup compacts the player grid. Require a fresh read of every
        // remaining item in the same order, with exactly one deletion.
        static bool Compacted(List<TagPrice> old,List<TagPrice> tags){
            if(old==null || tags.Count<3 || old.Count!=tags.Count+1 ||
               tags.Exists(t=>t.held || t.behindTooltip || t.qty<=0))return false;
            static int Order(TagPrice a,TagPrice b)=>a.y!=b.y?a.y.CompareTo(b.y):a.x.CompareTo(b.x);
            var before=new List<TagPrice>(old);
            before.Sort(Order);
            tags.Sort(Order);
            int skip=0,moved=0;
            for(int i=0;i<tags.Count;i++){
                var t=tags[i];
                var p=before[i+skip];
                if(!SameProduct(p.product,t.product) || p.qty!=t.qty || p.width!=t.width){
                    if(skip!=0)return false;
                    skip=1;
                    p=before[i+1];
                    if(!SameProduct(p.product,t.product) || p.qty!=t.qty || p.width!=t.width)return false;
                }
                if(p.panelOffset!=t.panelOffset || Order(t,p)>0)return false;
                if(Order(t,p)<0)moved++;
            }
            return skip==1 && moved>=2;
        }

        // Player loot can recenter and repack wide items across rows. Use only
        // fresh reads at the new positions, never the vanished price or count.
        static bool Repacked(List<TagPrice> old,List<TagPrice> tags){
            if(old==null || old.Count!=tags.Count+1 || tags.Count<3)return false;
            int moved=0;
            foreach(var t in tags){
                if(t.held || t.behindTooltip || t.qty<=0)return false;
                TagPrice match=null;
                foreach(var p in old){
                    if(!SameProduct(p.product,t.product) || p.width!=t.width || p.qty!=t.qty || p.panelOffset!=t.panelOffset)continue;
                    if(match!=null)return false;
                    match=p;
                }
                if(match==null)return false;
                foreach(var other in tags){
                    if(other==t)break;
                    if(SameProduct(other.product,t.product) && other.qty==t.qty && other.width==t.width)return false;
                }
                if(match.x!=t.x || match.y!=t.y)moved++;
            }
            return moved>=2;
        }

        // A single visible stack cannot win the multi-slot motion vote. Require
        // a fresh catalog read, the same count and the original icon contours.
        bool VerifiedMove(Bitmap frame,List<TagPrice> tags,TagPrice t,List<TagPrice> displayed,int top)
        {
            if(displayed==null || t.held || t.behindTooltip || t.qty<=0 || t.detail==null)return false;
            TagPrice match=null;
            foreach(var p in displayed){
                if(!SameProduct(p.product,t.product) || p.qty!=t.qty || p.width!=t.width || p.panelOffset!=t.panelOffset)continue;
                if(match!=null)return false;
                match=p;
            }
            if(match==null || match.detail==null || (match.held && !match.behindTooltip) || !previous.Contains(new Slot(match)))return false;
            foreach(var other in tags)
                if(other!=t && SameProduct(other.product,t.product) && other.qty==t.qty && other.width==t.width)return false;
            int dy=match.y-t.y,dx=match.x-t.x;
            if(top!=origin){
                if(dx!=0 || Math.Abs(dy)>112 || (dy+top-origin)%112!=0)return false;
                // With one exposed stack there is no second slot to vote. The
                // freshly read multi-item counter provides independent evidence.
                if(tags.Count==1 && t.qty>1 && match.hasCounter && t.hasCounter && SameCounter(frame,t))return true;
            }else{
                // Taking a single or wide item shifts later slots left, possibly across a row.
                if(dy is not (0 or 112) || dx+6*dy is not (112 or 224))return false;
            }
            // Subpixel scrolling can shift the sampled contours by one scanline.
            return InlineContours(match.detail,t.detail) ||
                InlineContours(match.detail,IconDetail(frame,t.x,t.y-1,t.width)) ||
                InlineContours(match.detail,IconDetail(frame,t.x,t.y+1,t.width));
        }

        // Only the renderer sees these short-lived labels. Never feed them back to
        // recognition, crafting, trading, pickup confirmation or the raid ledger.
        const int HoldMs=200;
        readonly List<(TagPrice tag,long seen,bool painted)> visible=new();
        public readonly List<Rectangle> Misses=new();
        int displayTop;

        // An item that scrolls out and back in can be validated on the first
        // fresh scan. History supplies reference contours, never a price or count.
        readonly Dictionary<((Product,int?),int,int,int),(short[] art,long seen)> references=new();
        long pruneAt;

        void RecoverVisible(Bitmap frame,List<TagPrice> raw,List<TagPrice> confirmed,long now,ref List<TagPrice> output){
            const int lifetime=1200;
            if(now>=pruneAt){
                foreach(var pair in references)
                    if(now-pair.Value.seen>lifetime)references.Remove(pair.Key);
                pruneAt=now+500;
            }
            foreach(var t in raw){
                if(t.qty<=0 || t.held || t.behindTooltip || t.detail==null)continue;
                var key=(Identity(t.product),t.qty,t.width,t.panelOffset);
                if(confirmed.Contains(t)){
                    references[key]=(t.detail,now);
                    continue;
                }
                if(output.Contains(t) || !references.TryGetValue(key,out var prior) ||
                    now<prior.seen || now-prior.seen>lifetime)continue;
                if(t.width==106 && t.product.max>1 && !SameCounter(frame,t))continue;
                if(!InlineContours(prior.art,t.detail,recognized:true) &&
                   !InlineContours(prior.art,IconDetail(frame,t.x,t.y-1,t.width)) &&
                   !InlineContours(prior.art,IconDetail(frame,t.x,t.y+1,t.width)))continue;
                if(output==confirmed)output=new List<TagPrice>(confirmed);
                output.Add(t);
            }
        }

        bool MatchesArt(Bitmap frame,TagPrice old,int y)
        {
            // A previous inline price may cover the moving icon. Ignore only
            // the part of its contours under that bar, never the stack digits.
            Span<bool> masked=stackalloc bool[280];
            masked.Clear();
            foreach(var entry in visible){
                var p=entry.tag;
                if(!entry.painted || p.x!=old.x || p.behindTooltip)continue;
                int right=p.width==218?120:70;
                for(int row=0;row<14;row++){
                    int v=y+30+3*row-p.y;
                    if(v<72 || v>104)continue;
                    for(int col=0;col<20 && 24+col*(old.width==218?9:3)<right;col++)
                        masked[row*20+col]=true;
                }
            }
            for(int d=-1;d<=1;d++){
                var current=IconDetail(frame,old.x,y+d,old.width);
                if(InlineContours(old.detail,current,masked))return true;
            }
            return false;
        }

        // The cursor can cover the digits while the same stack is highlighted.
        // Never bridge a positive new count, changed art, a grid move or a tooltip.
        bool CoveredStack(Bitmap frame,TagPrice old,List<TagPrice> raw,Point? pointer){
            if(old.width!=106 || old.behindTooltip || !HighlightRim(frame,old.x,old.y))return false;
            if(pointer.HasValue && !new Rectangle(old.x+36,old.y+22,70,84).Contains(pointer.Value))return false;
            var at=raw.Find(t=>t.y==old.y && t.x<old.x+106 && t.x+t.width>old.x);
            if(at!=null){
                if(at.behindTooltip || at.x!=old.x || at.width!=106 || !SameProduct(at.product,old.product) ||
                   at.panelOffset!=old.panelOffset || at.qty>0)return false;
            }else if(!Misses.Contains(new Rectangle(old.x,old.y,106,106)))return false;
            if(EmptyCorners(frame,old.x,old.y,106) || ConfirmedEye(frame,old.x+53,old.y+53))return false;
            int count=Amount(frame,old.x+74,old.y+77,false);
            if(CheckedCount(old.product,count)>0 && count!=old.qty)return false;
            // Match the original contours outside the cursor and price bar.
            // Replays without cursor coordinates mask the counter corner.
            var mask=pointer.HasValue?new Rectangle(pointer.Value.X-6,pointer.Value.Y-6,44,58):
                new Rectangle(old.x+55,old.y+48,51,58);
            Span<bool> covered=stackalloc bool[280];
            int exposed=0;
            for(int i=0;i<covered.Length;i++){
                covered[i]=mask.Contains(old.x+24+3*(i%20),old.y+30+3*(i/20));
                if(!covered[i])exposed++;
            }
            return exposed>=covered.Length/2 &&
                InlineContours(old.detail,IconDetail(frame,old.x,old.y),covered,recognized:at!=null);
        }

        List<TagPrice> lastGrid;
        List<TagPrice> tray;
        bool trayPending;
        TagPrice lastHighlight;
        TagPrice wideRead;
        bool wideMiss;
        long wideTime;
        List<TagPrice> reflow;
        TagPrice interrupted;
        long gridTime;

        // A pickup can warp the trailing slots for one frame. Only bridge a
        // broken row after an unchanged prefix, never an empty or searching slot.
        static bool TornRow(Bitmap frame,List<TagPrice> prior,List<TagPrice> raw,TagPrice highlight){
            if(raw.Count<2 || prior.Count-raw.Count<2)return false;
            for(int i=0;i<raw.Count;i++)
                if(raw[i].qty<=0 || raw[i].behindTooltip || new Slot(raw[i])!=new Slot(prior[i]))return false;
            var first=prior[raw.Count];
            // The pickup animation can fade the rim before the slots settle.
            if(first.y==prior[0].y || (first!=highlight && !HighlightRim(frame,first.x,first.y)) ||
               !Side(frame,first.x,first.y,1))return false;
            for(int i=raw.Count;i<prior.Count;i++){
                var p=prior[i];
                if(p.y!=first.y || p.x!=first.x+112*(i-raw.Count) || p.width!=106 ||
                   p.qty<=0 || Side(frame,p.x+105,p.y,-1) ||
                   EmptyCorners(frame,p.x,p.y,106) || ConfirmedEye(frame,p.x+53,p.y+53))return false;
            }
            return true;
        }

        // A lone weapon can alternate between a strong read and an ambiguous
        // silhouette under the pointer. Permit one missed scan, display only.
        List<TagPrice> WideRetry(Bitmap frame,List<TagPrice> raw,List<TagPrice> view,long now,Point? pointer){
            var old=wideRead;
            bool retry=wideMiss;
            bool recent=old!=null && now-wideTime is >=0 and <=240;
            wideRead=null;
            wideMiss=false;
            if(raw.Count==1){
                var t=raw[0];
                if(t.width!=218 || t.y!=533+t.panelOffset || t.qty!=1 || t.held || t.behindTooltip)return view;
                wideRead=t;
                wideTime=now;
                if(recent && retry && view.Count==0 && new Slot(t)==new Slot(old))
                    return new(){t};
            }else if(raw.Count==0 && view.Count==0 && recent && !retry && now-wideTime<=120 &&
                     Misses.Count==1 && Misses[0]==new Rectangle(old.x,old.y,218,106) &&
                     !EmptyCorners(frame,old.x,old.y,218) && !ConfirmedEye(frame,old.x+109,old.y+53)){
                wideRead=old;
                wideMiss=true;
                if((SameInlineArt(frame,old) || HoverDetail(frame,old,pointer,true)) &&
                   SameProduct(Identify(frame,old.x,old.y,SampleIcon(frame,old.x,old.y,true),
                     wide:true,container:true,priorIcon:old.product),old.product))
                    return new(){old};
            }
            return view;
        }

        static TagPrice OverlappingSlot(List<TagPrice> slots,TagPrice square){
            foreach(var p in slots)
                if(p.y==square.y && p.x<square.x+106 && p.x+p.width>square.x)return p;
            return null;
        }

        // Only renew a square from its exposed contours.
        // HoverDetail excludes the pointer and samples inside the glowing rim.
        List<TagPrice> TrayHover(Bitmap frame,List<TagPrice> raw,List<TagPrice> view,Point? pointer){
            var result=view;
            foreach(var old in tray){
                if(old.width!=106 || old.y!=533+old.panelOffset || old.qty<1 ||
                   old.detail==null || old.behindTooltip)continue;
                if(OverlappingSlot(view,old)!=null)continue;
                var read=OverlappingSlot(raw,old);
                if(read!=null && (read.x!=old.x || read.width!=106 ||
                   read.panelOffset!=old.panelOffset || read.behindTooltip || read.qty>0 && read.qty!=old.qty))continue;
                // A covered digit resets normal confirmation. On its return the
                // fresh item and count can immediately replace the painted row.
                if(!trayPending && read!=null && !read.held && SameProduct(read.product,old.product) && read.qty==old.qty){
                    if(result==view)result=new List<TagPrice>(view);
                    result.Add(read);
                    continue;
                }
                bool pointed=pointer.HasValue && new Rectangle(old.x,old.y,106,106).Contains(pointer.Value);
                bool glow=HighlightRim(frame,old.x,old.y);
                // A first reading needs a second visual match and a readable
                // counter. Never promote a competing product during reveal.
                bool sameCount=old.product.max!=1 && SameCounter(frame,old);
                if(trayPending && (!pointed || !glow || read!=null || !sameCount))continue;
                if(read!=null && !SameProduct(read.product,old.product) && (!sameCount || !SameInlineArt(frame,old)))continue;
                if(!glow && !pointed && read==null && !sameCount)continue;
                if(!TrayArtwork(frame,old,pointer))continue;
                // A bag's capacity badge is not a stack count.
                if(old.product.max!=1 && !sameCount &&
                   !(pointed && CoveredCounter(frame,old,pointer.Value)) &&
                   !(read!=null && SameProduct(read.product,old.product) && read.qty<1 && SameInlineArt(frame,old)))continue;
                if(result==view)result=new List<TagPrice>(view);
                result.Add(old);
            }
            if(result!=view)result.Sort((a,b)=>a.x.CompareTo(b.x));
            return result;
        }

        // A two- or three-slot tray can lose every fixed anchor after a pickup.
        // Only paint fresh survivors that moved exactly one slot to the left.
        static List<TagPrice> SmallShift(List<TagPrice> prior,List<TagPrice> raw,List<TagPrice> confirmed){
            if(prior.Count is <2 or >3 || raw.Count is <1 or >2 || raw.Count>prior.Count ||
               raw.Count==confirmed.Count)return confirmed;
            var view=confirmed;
            foreach(var t in raw){
                if(t.width!=106 || t.y!=533+t.panelOffset || t.held || t.behindTooltip ||
                   t.qty<1 || t.detail==null || confirmed.Contains(t))continue;
                var source=prior.Find(p=>p.x==t.x+112 && p.y==t.y && p.width==106);
                if(source==null || !SameProduct(source.product,t.product) || source.qty!=t.qty ||
                   source.panelOffset!=t.panelOffset || source.detail==null ||
                   !prior.Exists(p=>p.x==t.x && p.y==t.y && p.width==106 && !SameProduct(p.product,t.product)) ||
                   raw.Exists(p=>p!=t && SameProduct(p.product,t.product)) ||
                   !InlineContours(source.detail,t.detail,recognized:true))continue;
                if(view==confirmed)view=new List<TagPrice>(confirmed);
                view.Add(t);
            }
            if(view!=confirmed)view.Sort((a,b)=>a.x.CompareTo(b.x));
            return view;
        }

        // Left-click filtering removes the source before confirmation. An
        // adjacent item under its tooltip may be invisible for this scan.
        List<TagPrice> ClickSurvivor(Bitmap frame,TagPrice removed,Point? pointer){
            if(lastGrid.Count!=2 || new Slot(lastGrid[0])!=new Slot(removed))return null;
            var next=lastGrid[1];
            if(next.x!=removed.x+112 || next.y!=removed.y || next.width!=106 ||
               !next.behindTooltip || next.tooltipSource!=removed.x || next.qty<=0 ||
               !ItemTooltip(frame,removed,pointer) || EmptyCorners(frame,next.x,next.y,106) ||
               ConfirmedEye(frame,next.x+53,next.y+53))return null;
            return new(){next};
        }

        // A reveal can briefly classify the same artwork as another product.
        // Bridge one disagreement and the first matching read on return, display only.
        List<TagPrice> GridDisplay(Bitmap frame,List<TagPrice> raw,List<TagPrice> confirmed,long now)
        {
            var prior=lastGrid;
            var highlight=lastHighlight;
            lastHighlight=null;
            // Only a slot followed by another on this row can start a torn suffix.
            for(int i=confirmed.Count-2;i>=2;i--){
                var t=confirmed[i];
                if(t.y!=confirmed[i+1].y || t.y==confirmed[0].y || t.width!=106 || t.behindTooltip)continue;
                if(HighlightRim(frame,t.x,t.y)){lastHighlight=t;break;}
            }
            var beforeMove=reflow;
            reflow=null;
            var retry=interrupted;
            long elapsed=now-gridTime;
            lastGrid=confirmed;
            gridTime=now;
            interrupted=null;
            if(prior==null || elapsed<0 || elapsed>HoldMs)return confirmed;
            if(elapsed<=120 && raw.Count>confirmed.Count){
                var small=SmallShift(beforeMove??prior,raw,confirmed);
                if(small!=confirmed)return small;
            }
            // Slower scans can go straight from a full row to its new positions.
            var sourceGrid=beforeMove ?? (elapsed<=120 && confirmed.Count>=2 ? prior : null);
            if(sourceGrid!=null && raw.Count==sourceGrid.Count-1 && raw.Count>confirmed.Count){
                var moved=new List<TagPrice>(raw);
                if(Compacted(sourceGrid,moved))return moved;
            }
            if(beforeMove==null && elapsed<=120 && raw.Count==confirmed.Count &&
               Misses.Count==0 && TornRow(frame,prior,raw,highlight)){
                reflow=prior;
                return prior;
            }
            if(raw.Count!=confirmed.Count+1)return confirmed;
            // Confirm preserves raw order, omitting unconfirmed slots.
            for(int i=0;i<raw.Count;i++){
                var t=raw[i];
                if(i<confirmed.Count && confirmed[i]==t)continue;
                if(t.width!=106 || t.held || t.behindTooltip || t.qty<=0)return confirmed;
                // During reveal the bag can shrink by one wide weapon before
                // the next icon appears. Confirm a unique, freshly read survivor.
                if(t.detail!=null && prior.Count==raw.Count+1 && confirmed.Count>0 &&
                   !raw.Exists(p=>p!=t && SameProduct(p.product,t.product))){
                    TagPrice source=null;
                    foreach(var p in prior){
                        if(!SameProduct(p.product,t.product))continue;
                        if(source!=null)return confirmed;
                        source=p;
                    }
                    if(source!=null && source.detail!=null &&
                       source.width==t.width && source.qty==t.qty && source.panelOffset==t.panelOffset &&
                       source.y==t.y && source.x-t.x is 112 or 224 && InlineContours(source.detail,t.detail)){
                        var moved=new List<TagPrice>(confirmed);
                        moved.Insert(i,t);
                        return moved;
                    }
                }
                var old=retry;
                if(old==null){
                    foreach(var p in prior)
                        if(p.x==t.x && p.y==t.y){old=p;break;}
                }
                if(old==null || old.held || old.behindTooltip || old.x!=t.x || old.y!=t.y ||
                   old.width!=t.width || old.panelOffset!=t.panelOffset || old.qty!=t.qty ||
                   (old.product.name==t.product.name)!=(retry!=null) ||
                   !SameInlineArt(frame,old) || EmptyCorners(frame,t.x,t.y,t.width) ||
                   ConfirmedEye(frame,t.x+53,t.y+53))return confirmed;
                if(retry==null)interrupted=old;
                var view=new List<TagPrice>(confirmed);
                view.Insert(i,old);
                return view;
            }
            return confirmed;
        }

        public List<TagPrice> ForDisplay(Bitmap frame,List<TagPrice> raw,List<TagPrice> confirmed,int top,long now,bool pressed,Point? pointer=null,TagPrice removed=null)
        {
            bool smallClick=pressed && top==0 && removed!=null && removed.width==106 &&
                removed.y==533+removed.panelOffset && lastGrid?.Count is 2 or 3 && now-gridTime is >=0 and <=120 &&
                lastGrid.Exists(p=>new Slot(p)==new Slot(removed));
            var survivor=smallClick && raw.Count==0 ? ClickSurvivor(frame,removed,pointer) : null;
            if(top!=0 || pressed){
                tray=null;
                wideRead=null;
                wideMiss=false;
                reflow=smallClick && (survivor!=null || confirmed.Count>0) ? lastGrid : null;
                lastGrid=reflow!=null ? confirmed : null;
                gridTime=now;
                lastHighlight=null;
                interrupted=null;
            }
            if(top<=0 || pressed){
                references.Clear();
                visible.Clear();
                displayTop=0;
                if(top!=0 || pressed)return survivor??confirmed;
                bool check=tray!=null && now-gridTime is >=0 and <=HoldMs;
                var view=WideRetry(frame,raw,GridDisplay(frame,raw,confirmed,now),now,pointer);
                if(check && gridDepth==0)view=TrayHover(frame,raw,view,pointer);
                tray=gridDepth==0 && view.Count>0 ? view : null;
                trayPending=gridDepth==0 && view.Count==0 && raw.Count==1 && raw[0].width==106 &&
                    !raw[0].held && raw[0].qty>0 && raw[0].hasCounter;
                if(trayPending)tray=raw;
                return view;
            }
            var output=confirmed;
            RecoverVisible(frame,raw,confirmed,now,ref output);
            var next=new List<(TagPrice tag,long seen,bool painted)>();
            foreach(var t in output)
                if(!t.behindTooltip && !t.held && t.qty>0 && t.detail!=null)next.Add((t,now,true));
            foreach(var entry in visible){
                var old=entry.tag;
                if(now<entry.seen || now-entry.seen>HoldMs)continue;
                if(entry.painted && top==displayTop && old.width==106 && old.product.max>1){
                    var changed=raw.Find(t=>t.x==old.x && t.y==old.y && t.width==old.width &&
                        SameProduct(t.product,old.product) && t.panelOffset==old.panelOffset && t.qty>0 && t.qty!=old.qty);
                    if(changed!=null && !changed.held && !changed.behindTooltip && changed.detail!=null &&
                        !output.Contains(changed) && SameCounter(frame,changed) && MatchesArt(frame,old,changed.y)){
                        if(output==confirmed)output=new List<TagPrice>(confirmed);
                        output.Add(changed);
                        next.Add((changed,now,true));
                        continue;
                    }
                }
                if(entry.painted && top==displayTop && CoveredStack(frame,old,raw,pointer)){
                    if(output==confirmed)output=new List<TagPrice>(confirmed);
                    output.RemoveAll(t=>t.x==old.x && t.y==old.y && t.qty<1);
                    output.Add(old);
                    // A fresh visual match renews the reference, not a timer-only hold.
                    next.Add((old,now,true));
                    continue;
                }
                // After a missed scan, the regular two-scan confirmation restarts.
                // Rejoin a unique fresh read without feeding a held label into it.
                bool Aligned(int y)=>Math.Abs(y-old.y)<=112 && (y-old.y+displayTop-top)%112==0 &&
                    (top!=displayTop || y==old.y);
                TagPrice match=null;
                bool ambiguous=false;
                foreach(var t in raw){
                    if(t.x!=old.x || t.panelOffset!=old.panelOffset || t.width!=old.width ||
                        !SameProduct(t.product,old.product) || t.qty!=old.qty || !Aligned(t.y))continue;
                    if(match!=null){ambiguous=true;break;}
                    match=t;
                }
                if(ambiguous)continue;
                if(match!=null){
                    if(output.Contains(match) || match.held || match.behindTooltip || match.detail==null)continue;
                    if(!(match.hasCounter && SameCounter(frame,match)) && !MatchesArt(frame,old,match.y))continue;
                    if(output==confirmed)output=new List<TagPrice>(confirmed);
                    output.Add(match);
                    // Preserve the unobscured reference through the transition.
                    next.Add((new TagPrice{x=match.x,y=match.y,width=match.width,panelOffset=match.panelOffset,
                        product=match.product,qty=match.qty,detail=old.detail,hasCounter=match.hasCounter},now,true));
                    continue;
                }
                foreach(var rect in Misses){
                    if(rect.X!=old.x || rect.Width!=old.width)continue;
                    if(!Aligned(rect.Y))continue;
                    if(raw.Exists(t=>t.y==rect.Y && t.x<rect.Right && t.x+t.width>rect.X))continue;
                    // Even before the first label, a price strip may disrupt the
                    // full template. Verify the stationary stack from art and digits.
                    if(!entry.painted && (rect.Y!=old.y || !SameCounter(frame,old) || !SameIcon(frame,old)))continue;
                    var candidate=new TagPrice{x=old.x,y=rect.Y,width=old.width,panelOffset=old.panelOffset,
                        product=old.product,qty=old.qty,detail=old.detail,hasCounter=old.hasCounter,held=true};
                    if((old.product.max>1 || old.qty>1) && !SameCounter(frame,candidate))continue;
                    if(!MatchesArt(frame,old,rect.Y))continue;
                    if(match!=null){ambiguous=true;break;}
                    match=candidate;
                }
                if(ambiguous || match==null || output.Exists(t=>t.x==match.x && t.y==match.y))continue;
                if(output==confirmed)output=new List<TagPrice>(confirmed);
                output.Add(match);
                next.Add((match,match.hasCounter && match.qty>1 ? now : entry.seen,true));
            }
            // A newly exposed stack can move before its second scan. It must
            // match another positive read before it may ever become visible.
            foreach(var t in raw)
                if(!t.held && !t.behindTooltip && t.qty>1 && t.hasCounter && t.detail!=null &&
                    !output.Contains(t) && SameCounter(frame,t))
                    next.Add((t,now,false));
            visible.Clear();
            visible.AddRange(next);
            displayTop=top;
            return output;
        }

        public List<TagPrice> Confirm(Bitmap frame,List<TagPrice> tags,int top,long now,bool pressed=false,List<TagPrice> displayed=null)
        {
            if(top<0 || now<last || now-last>500 || (top>0)!=(origin>0))Clear();
            bool playerMove=top>0 && origin>0 && !pressed && now-last<=180;
            int dy=pressed?0:Motion(tags,top);
            bool compact=top==0 && last!=0 && (Compacted(displayed,tags) ||
                (now-last<=180 && Repacked(displayed,tags)));
            if(pressed || top!=origin)recent.Clear();
            if(recent.Count>0) {
                expired.Clear();
                foreach(var pair in recent) {
                    var p=pair.Key;
                    TagPrice current=null;
                    foreach(var tag in tags)
                        if(tag.y==p.Y && tag.x<p.X+p.Width && tag.x+tag.width>p.X) { current=tag; break; }
                    if(now-pair.Value>450 || (current!=null ? new Slot(current)!=p :
                       EmptyCorners(frame,p.X,p.Y,p.Width) || ConfirmedEye(frame,p.X+p.Width/2,p.Y+53)))
                        expired.Add(p);
                }
                foreach(var p in expired)recent.Remove(p);
            }
            var shown=new List<TagPrice>(tags.Count);
            SingleRepeated=false;
            foreach(var t in tags) {
                var slot=new Slot(t);
                bool repeat=previous.Contains(slot);
                if(!repeat && !compact && !recent.ContainsKey(slot) &&
                   !(playerMove && VerifiedMove(frame,tags,t,displayed,top)) &&
                   !(dy!=0 && !t.held && t.qty>0 && previous.Contains(slot with { Y=t.y-dy })))continue;
                shown.Add(t);
                SingleRepeated=tags.Count==1 && repeat;
                if(!pressed && !t.held && !t.behindTooltip && t.qty>0)
                    recent[slot]=now;
            }
            previous.Clear();
            foreach(var t in tags)previous.Add(new Slot(t));
            origin=top;
            last=now;
            return shown;
        }
    }
}
