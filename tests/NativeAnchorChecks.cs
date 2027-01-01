// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

// Optional offline fixture. Build Harness=RaidChecks with StartupObject=NativeAnchorChecks.
// Pass the Universal-03/raid directory. No capture, application window or network.
static class NativeAnchorChecks {
    static int Main(string[] args){
        if(args.Length!=1){Console.Error.WriteLine("Expected the Universal-03/raid fixture directory");return 2;}
        try{Loot.CheckNativeAnchors(args[0]);return 0;}
        catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}

partial class Loot {
    static void CheckClippedGrid(){
        const int pad=11;
        using var tile=new Bitmap(36+2*pad,36+2*pad);
        void Check(Point shift,int radius,int cover,int tolerance){
            using(var g=Graphics.FromImage(tile)){
                g.Clear(Color.Black);
                int x=pad+shift.X,y=pad+shift.Y;
                if(radius==0){
                    // Bounds of the five bright cells in the 36 px loot icon.
                    foreach(var r in new[]{new Rectangle(0,0,11,11),new Rectangle(12,0,12,11),
                        new Rectangle(25,0,11,11),new Rectangle(12,13,12,10),new Rectangle(0,25,11,11)})
                        g.FillRectangle(Brushes.White,x+r.X,y+r.Y,r.Width,r.Height);
                }else foreach(var p in new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)})
                    g.FillRectangle(Brushes.White,x+p.X-radius,y+p.Y-radius,2*radius+1,2*radius+1);
                if(cover>0)g.FillRectangle(Brushes.Black,x,y,36,cover);
            }
            var found=PanelRecognition.Locate(tile,pad,1);
            if(found is not Point pnt || Math.Abs(pnt.X-shift.X)>tolerance || Math.Abs(pnt.Y-shift.Y)>tolerance)
                throw new Exception($"Grid {shift} radius {radius} top {cover} got {found}");
        }
        foreach(int d in new[]{5,8}){
            Check(new Point(d,0),3,0,0);
            Check(new Point(0,d),3,0,0);
        }
        // Keep a covered top row from moving a near-edge grid into the interior.
        Check(new Point(4,-7),4,2,1);
        Check(new Point(5,-7),0,2,1);
        Check(new Point(0,-5),4,2,1);
    }

    internal static void CheckNativeAnchors(string folder){
        CheckPanelSamples();
        CheckClippedGrid();
        var mode=CaptureMode.Raid;
        Bitmap Frame(string name)=>new Bitmap(Path.Combine(folder,name+".bmp"));
        using(var wide=new WideFrame(new(2560,720),mode)){
            scale=DisplayScale(wide.Size);
            void Check(string name,PanelKind wanted){
                using var src=Frame(name);
                if(src.Size!=wide.Size)throw new InvalidDataException(name);
                using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(src,0,0);
                wide.Select(mode);
                var actual=PanelRecognition.Detect(wide,mode,640,false);
                if(actual!=wanted || !wide.Shift.IsEmpty)
                    throw new Exception($"{name} expected {wanted}, got {actual} at {wide.Shift}");
            }
            Check("a-019",PanelKind.None);
            Check("a-030",PanelKind.LootGrid);
            Check("a-049",PanelKind.LootGrid);
            Check("a-058",PanelKind.SplitBag);
            // The tag covers the lower cells. Never align the bag to the price text.
            Check("a-059",PanelKind.None);
            Check("a-061",PanelKind.SplitBag);
            Check("a-062",PanelKind.SplitBag);
            Check("a-064",PanelKind.SplitBag);
            Check("b-005",PanelKind.SplitBag);
            Check("c-003",PanelKind.None);
        }
        using var bag=Frame("a-058");
        using var grid=Frame("a-030");
        foreach(var size in new[]{new Size(1920,1080),new Size(1680,1050),new Size(3840,1080)}){
            using var wide=new WideFrame(size,mode);
            scale=DisplayScale(size);
            int left=ViewLeft(size,scale);
            foreach(bool inventory in new[]{true,false}){
                var r=inventory?PanelRecognition.Inventory:PanelRecognition.Grid;
                var kind=inventory?(left==0?PanelKind.Bag:PanelKind.SplitBag):PanelKind.LootGrid;
                int origin=inventory?0:left;
                var tile=new Rectangle((inventory?0:640)+r.X/2-16,r.Y/2-16,50,50);
                foreach(var shift in new[]{Point.Empty,new Point(8,-8),new Point(-8,8),
                    new Point(-8,0),new Point(8,0),new Point(-5,-5)}){
                    wide.Select(mode);
                    using(var g=Graphics.FromImage(wide.Image)){
                        g.Clear(Color.Black);
                        g.InterpolationMode=InterpolationMode.Bilinear;
                        g.PixelOffsetMode=PixelOffsetMode.Half;
                        var dst=new RectangleF(origin+(r.X-32)*scale+shift.X,(r.Y-32)*scale+shift.Y,100*scale,100*scale);
                        g.DrawImage(inventory?bag:grid,dst,tile,GraphicsUnit.Pixel);
                    }
                    var found=PanelRecognition.Detect(wide,mode,left,false);
                    bool aligned=shift.IsEmpty?wide.Shift.IsEmpty:
                        Math.Abs(wide.Shift.X-shift.X)<=1 && Math.Abs(wide.Shift.Y-shift.Y)<=1 &&
                        wide.ShiftedHeader==r && wide.ShiftedOrigin==origin;
                    if(found!=kind || !aligned)
                        throw new Exception($"{size} {kind} {shift} got {found} at {wide.Shift}");
                }
            }
        }
        Console.WriteLine("PASS native panel anchors, occlusion, recovery and scaled offsets");
    }
}
