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

        public List<TagPrice> Confirm(Bitmap frame,List<TagPrice> tags,int top,long now,bool pressed=false,List<TagPrice> displayed=null)
        {
            if(top<0 || now<last || now-last>500 || (top>0)!=(origin>0))Clear();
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
