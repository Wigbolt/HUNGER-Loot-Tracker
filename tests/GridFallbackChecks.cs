// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    internal static void CheckGridFallback(){
        const CaptureMode raid=CaptureMode.Raid;
        using var frame=new Bitmap(2560,1440);
        int misses=0;
        foreach(var size in new[]{new Size(1920,1080),new Size(1680,1050),
            new Size(2560,1440),new Size(2304,1440),new Size(1920,1200),new Size(2560,1600)}){
            using var source=new WideFrame(size,raid);
            scale=DisplayScale(size);
            int left=ViewLeft(size,scale);
            if(DeferGridHud(null,left,1,false))throw new Exception("GDI fallback was deferred");
            foreach(bool bag in new[]{true,false})foreach(int dx in new[]{0,8}){
                var icon=bag?PanelRecognition.Inventory:PanelRecognition.Grid;
                using(var g=Graphics.FromImage(source.Image)){
                    g.Clear(Color.Black);
                    g.TranslateTransform(left+dx,0);
                    g.ScaleTransform(scale,scale);
                    DrawPanelAnchor(g,icon.X,icon.Y,3);
                    int x=1314;
                    foreach(var c in new[]{Color.FromArgb(188,163,108),Color.FromArgb(182,175,167),Color.FromArgb(147,119,100)}){
                        using var brush=new SolidBrush(c);
                        g.FillRectangle(brush,x-15,124,31,31);
                        x+=107;
                    }
                }
                source.Select(raid);
                var regions=source.PanelRegions();
                if(regions?.Length!=5 || Math.Abs(source.Shift.X-dx)>1 ||
                   PanelRecognition.Detect(source,raid,left,false)!=(bag?PanelKind.Bag:PanelKind.LootGrid))
                    throw new Exception($"Missing {size} bag={bag} dx={dx} shift={source.Shift}");
                if(bag)continue;
                bool wait=DeferGridHud(source,left,1,false);
                // Only expose the grid heading and the coins. The bag itself is covered.
                using(var g=Graphics.FromImage(frame)){
                    g.Clear(Color.Black);
                    for(int i=3;i<5;i++){
                        var r=regions[i];
                        var dst=new RectangleF((r.X-left-source.Shift.X)/scale,(r.Y-source.Shift.Y)/scale,
                            r.Width/scale,r.Height/scale);
                        if(scale==1){
                            if(!source.Copy(g,r,(int)dst.X,(int)dst.Y))throw new Exception("Native tile");
                        }else if(!source.TryScalePanel(g,r,dst))throw new Exception("Scaled tile");
                    }
                }
                var label=ReadPanel(frame,10,out var reading);
                if(!Header(frame,icon.X,icon.Y) || !PouchAnchor(frame,1314,139) || reading.valid)
                    throw new Exception($"Fixture {size} dx={dx}: header={Header(frame,icon.X,icon.Y)} coins={PouchAnchor(frame,1314,139)} {label}");
                var result=new PanelResult(false,label,reading);
                bool shown=!wait || ConfirmGridHud(true,result,frame);
                Console.WriteLine($"{size.Width}x{size.Height} dx={dx} wait={wait} shown={shown}");
                if(!shown || (dx==0 && wait))misses++;
                if(dx==0){
                    // The same pixels, now outside the freshly selected Hub plan.
                    source.Select(CaptureMode.Hub);
                    if(!DeferGridHud(source,left,1,false))throw new Exception("Stale Hub coins");
                }
            }
        }
        if(misses!=0)throw new Exception($"Missed confirmed loot grids: {misses}");
        Console.WriteLine("PASS shifted loot and inventory anchors, obscured grid and stale Hub samples");
    }
}
