// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    StorageMarks storageMarks;
    Shelf markedShelf;
    void HideStorageMarks(){
        markedShelf=null;
        storageMarks?.Hide();
        SetQuestSlots(true,Array.Empty<QuestSlot>());
    }
    static IEnumerable<QuestSlot> StorageQuestSlots(StorageScan scan,Shelf frame,int origin,float zoom){
        if(frame==null || scan.Verifying || frame.Capacity!=scan.Current.Capacity || frame.Used!=scan.Current.Used)yield break;
        foreach(var (id,p) in frame.Visible){
            if(!scan.Current.Confirmed(id) || scan.Current.Manual.Contains(id) || scan.Current.Slots[id]!=frame.Read[id])continue;
            yield return StorageQuestSlot(scan,p,frame.Read[id].Name,origin,zoom);
        }
    }
    static QuestSlot StorageQuestSlot(StorageScan scan,Point p,string name,int origin,float zoom){
        int Pixel(int value)=>(int)Math.Round(value*zoom);
        return new(Rectangle.FromLTRB(origin+Pixel(p.X),Pixel(p.Y),
            origin+Pixel(p.X+(scan.Weapons?218:106)),Pixel(p.Y+106)),name);
    }
    // A native tooltip can hide the thumb before the card's dwell timer fires.
    // Keep only the independently re-read item under the pointer. Neither the
    // old page nor a price alone may introduce a new or contradictory badge.
    static IEnumerable<QuestSlot> HoverQuestSlots(StorageScan scan,Shelf frame,Shelf prior,
        Entry hover,Point pointer,int origin,float zoom){
        var slots=StorageQuestSlots(scan,frame,origin,zoom);
        if(frame?.MarkerNeighbours!=null)slots=slots.Concat(StorageQuestSlots(scan,frame.MarkerNeighbours,origin,zoom));
        if(scan.Verifying || hover is not {slot:-1 or 1,count:>0} ||
            hover.bounds.Left>=1280 || !hover.bounds.Contains(pointer) ||
            hover.bounds.Width!=(scan.Weapons?218:106) ||
            (frame!=null && (frame.Used!=scan.Current.Used || frame.Capacity!=scan.Current.Capacity)))return slots;
        bool AtPointer(Point p)=>p.X==hover.bounds.Left && Math.Abs(p.Y-hover.bounds.Top)<=1;
        if(frame!=null && (frame.Visible.Any(s=>AtPointer(s.At)) ||
            frame.MarkerNeighbours?.Visible.Any(s=>AtPointer(s.At))==true))return slots;
        // A numbered unread slot is stronger than the last page. With the
        // thumb hidden, require a matching observation from before the hover.
        bool numbered=frame is {Partial:false};
        if(!numbered && (prior==null || prior.Used!=scan.Current.Used || prior.Capacity!=scan.Current.Capacity))return slots;
        var positions=numbered?frame.Unread.Select(s=>(s.Key,s.Value)):prior.Visible;
        foreach(var (id,p) in positions){
            if(!AtPointer(p) || !scan.Current.Confirmed(id) || scan.Current.Manual.Contains(id))continue;
            var old=scan.Current.Slots[id];
            if((!numbered && prior.Read[id]!=old) || old.Name!=hover.item.name || old.Units!=hover.count ||
                frame?.Read.ContainsKey(id)==true || frame?.MarkerNeighbours?.Read.ContainsKey(id)==true)return slots;
            return slots.Append(StorageQuestSlot(scan,p,old.Name,origin,zoom));
        }
        return slots;
    }
    void UpdateStorageMarks(Shelf frame){
        var points=storageScan.Markers(frame);
        storageScan.TrackReview(frame);
        bool covered=storageScan.CoveredViewport;
        var hover=frame!=null || covered ? (hoverSample?stashItem:questOnlyHover) : null;
        SetQuestSlots(true,HoverQuestSlots(storageScan,frame,markedShelf,hover,GridCursor,viewLeft,scale));
        if(storageScan.Verifying)markedShelf=null;
        else if(!covered)markedShelf=frame;
        if(points.Length==0){storageMarks?.Hide();return;}
        if(MarkersPaused)return;
        ListenForWheel(true);
        storageMarks??=new StorageMarks();
        storageMarks.Place(points,viewLeft,scale);
    }

    // Only the small corner rectangles belong to this click-through window.
    // They sit outside the central icon samples and the quantity digits.
    sealed class StorageMarks:Glass {
        Point[] marks=Array.Empty<Point>();
        int diameter;
        public void Place(Point[] slots,int origin,float zoom){
            int d=Math.Max(11,(int)Math.Round(19*zoom));
            var next=slots.Select(p=>new Point(origin+(int)Math.Round((p.X+5)*zoom),
                (int)Math.Round((p.Y+81)*zoom))).ToArray();
            if(diameter!=d || !marks.SequenceEqual(next)){
                marks=next;diameter=d;
                var area=Rectangle.FromLTRB(next.Min(p=>p.X),next.Min(p=>p.Y),
                    next.Max(p=>p.X)+d,next.Max(p=>p.Y)+d);
                var region=new Region();
                region.MakeEmpty();
                foreach(var p in marks)region.Union(new Rectangle(p.X-area.X,p.Y-area.Y,d,d));
                Bounds=area;
                Region=region;
                Invalidate();
            }
            if(!Visible)Show();
        }
        protected override void OnPaint(System.Windows.Forms.PaintEventArgs e){
            foreach(var p in marks)AlertIcon(e.Graphics,new(p.X-Left,p.Y-Top,diameter,diameter));
        }
    }
    static void AlertIcon(Graphics g,Rectangle r){
        using var fill=new SolidBrush(Color.FromArgb(188,37,29));
        using var line=new Pen(Color.FromArgb(255,176,139));
        g.FillEllipse(Brushes.Black,r);
        r.Inflate(-1,-1);
        g.FillEllipse(fill,r);
        g.DrawEllipse(line,r);
        int w=Math.Max(2,r.Width/6),x=r.X+(r.Width-w)/2;
        g.FillRectangle(Brushes.White,x,r.Y+r.Height/6,w,r.Height*2/5);
        g.FillRectangle(Brushes.White,x,r.Y+r.Height*7/10,w,w);
    }
}
