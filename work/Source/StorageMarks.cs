// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    StorageMarks storageMarks;
    void UpdateStorageMarks(Shelf frame){
        var points=storageScan.Markers(frame);
        if(points.Length==0){storageMarks?.Hide();return;}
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
