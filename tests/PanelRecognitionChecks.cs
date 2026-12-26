// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    static void DrawPanelAnchor(Graphics g,int x,int y,int radius){
        foreach(var p in new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)})
            g.FillRectangle(Brushes.White,x+p.X-radius,y+p.Y-radius,2*radius+1,2*radius+1);
    }

    static void CheckClippedAnchor(){
        const int pad=11;
        using var tile=new Bitmap(36+2*pad,36+2*pad);
        // A 7px cell centred at +5 also matches at +8. A real +8 must stay there.
        foreach(int dx in new[]{5,8}){
            using(var g=Graphics.FromImage(tile)){
                g.Clear(Color.Black);
                DrawPanelAnchor(g,pad+dx,pad,3);
            }
            var actual=PanelRecognition.Locate(tile,pad,1);
            if(actual!=new Point(dx,0))throw new Exception($"Clipped anchor expected ({dx},0), got {actual}");
        }
        Console.WriteLine("PASS clipped panel anchor +5 and true edge +8");
    }

    sealed class SampleFixture : IPanelSamples, IDisposable {
        readonly Bitmap tile=new(239,44);
        public Rectangle hit;
        public int origin,reads;
        public (Bitmap,int,int) Sample(Rectangle area,int left){
            reads++;
            using var g=Graphics.FromImage(tile);
            g.Clear(Color.Black);
            if(area==hit && left==origin)DrawPanelAnchor(g,0,0,2);
            return (tile,0,0);
        }
        public void Dispose()=>tile.Dispose();
    }

    static void CheckPanelSamples(){
        using var sample=new SampleFixture();
        void Check(Rectangle hit,int origin,CaptureMode mode,bool previous,PanelKind kind,int reads){
            sample.hit=hit;sample.origin=origin;sample.reads=0;
            if(PanelRecognition.Detect(sample,mode,1280,previous)!=kind || sample.reads!=reads)
                throw new Exception($"Panel {kind} reads {sample.reads}");
        }
        Check(PanelRecognition.Grid,1280,CaptureMode.All,false,PanelKind.LootGrid,1);
        Check(PanelRecognition.Inventory,1280,CaptureMode.Raid,false,PanelKind.Bag,2);
        Check(PanelRecognition.Inventory,0,CaptureMode.Raid,false,PanelKind.SplitBag,3);
        Check(PanelRecognition.Inventory,0,CaptureMode.Raid,true,PanelKind.SplitBag,4);
        Check(PanelRecognition.Grid,1280,CaptureMode.Hub,false,PanelKind.Hover,1);
        Check(default,0,CaptureMode.All,false,PanelKind.None,5);
        Console.WriteLine("PASS isolated panel decisions and probe short circuits");
    }
}
