// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot
{
    // Display confirmation only. No screenshots, inferred pickups or inventory state.
    sealed class ContainerMemory
    {
        // Average keys can be represented by a fresh Product on each scan.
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
                if(p.product!=t.product || p.qty!=t.qty || p.width!=t.width){
                    if(skip!=0)return false;
                    skip=1;
                    p=before[i+1];
                    if(p.product!=t.product || p.qty!=t.qty || p.width!=t.width)return false;
                }
                if(p.panelOffset!=t.panelOffset || Order(t,p)>0)return false;
                if(Order(t,p)<0)moved++;
            }
            return skip==1 && moved>=2;
        }

        // A single visible stack cannot win the multi-slot motion vote. Require
        // a fresh catalog read, the same count and the original icon contours.
        bool VerifiedMove(Bitmap frame,List<TagPrice> tags,TagPrice t,List<TagPrice> displayed,int top)
        {
            if(displayed==null || t.held || t.behindTooltip || t.qty<=0 || t.detail==null)return false;
            TagPrice match=null;
            foreach(var p in displayed){
                if(p.product!=t.product || p.qty!=t.qty || p.width!=t.width || p.panelOffset!=t.panelOffset)continue;
                if(match!=null)return false;
                match=p;
            }
            if(match==null || match.detail==null || (match.held && !match.behindTooltip) || !previous.Contains(new Slot(match)))return false;
            foreach(var other in tags)
                if(other!=t && other.product==t.product && other.qty==t.qty && other.width==t.width)return false;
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
        readonly Dictionary<(Product,int,int,int),(short[] art,long seen)> references=new();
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
                var key=(t.product,t.qty,t.width,t.panelOffset);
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
                if(at.behindTooltip || at.x!=old.x || at.width!=106 || at.product!=old.product ||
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
        TagPrice interrupted;
        long gridTime;

        // A reveal can briefly classify the same artwork as another product.
        // Bridge one disagreement and the first matching read on return, display only.
        List<TagPrice> GridDisplay(Bitmap frame,List<TagPrice> raw,List<TagPrice> confirmed,long now)
        {
            var prior=lastGrid;
            var retry=interrupted;
            long elapsed=now-gridTime;
            lastGrid=confirmed;
            gridTime=now;
            interrupted=null;
            if(prior==null || elapsed<0 || elapsed>HoldMs || raw.Count!=confirmed.Count+1)return confirmed;
            // Confirm preserves raw order, omitting unconfirmed slots.
            for(int i=0;i<raw.Count;i++){
                var t=raw[i];
                if(i<confirmed.Count && confirmed[i]==t)continue;
                if(t.width!=106 || t.held || t.behindTooltip || t.qty<=0)return confirmed;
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

        public List<TagPrice> ForDisplay(Bitmap frame,List<TagPrice> raw,List<TagPrice> confirmed,int top,long now,bool pressed,Point? pointer=null)
        {
            if(top!=0 || pressed){
                lastGrid=null;
                interrupted=null;
            }
            if(top<=0 || pressed){
                references.Clear();
                visible.Clear();
                displayTop=0;
                return top==0 && !pressed ? GridDisplay(frame,raw,confirmed,now) : confirmed;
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
                        t.product==old.product && t.panelOffset==old.panelOffset && t.qty>0 && t.qty!=old.qty);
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
                        t.product!=old.product || t.qty!=old.qty || !Aligned(t.y))continue;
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
            bool compact=top==0 && last!=0 && Compacted(displayed,tags);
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
