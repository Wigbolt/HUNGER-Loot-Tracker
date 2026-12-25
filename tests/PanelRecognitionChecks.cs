// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    sealed class SampleFixture : IPanelSamples, IDisposable {
        readonly Bitmap tile=new(239,44);
        public Rectangle hit;
        public int origin,reads;
        public (Bitmap,int,int) Sample(Rectangle area,int left){
            reads++;
            using var g=Graphics.FromImage(tile);
            g.Clear(Color.Black);
            if(area==hit && left==origin)
                foreach(var p in new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)})
                    g.FillRectangle(Brushes.White,p.X-2,p.Y-2,5,5);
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
