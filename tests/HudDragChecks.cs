// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    public static void DragChecks(){
        Init();
        CheckHudDrag();
    }
    static void CheckShiftedHud(){
        // A visible End raid button must not change the next capture, including
        // split and centred inventories when switching to ultrawide and back.
        var style=new HudStyle{side="Left",counter=30};
        var icon=PanelRecognition.Inventory;
        foreach(var (width,left) in new[]{(1280,0),(2560,0),(2560,640),(1280,0)}){
            var area=new Rectangle(0,0,width,720);
            using var frame=new WideFrame(area.Size,CaptureMode.Raid);
            var box=new Rectangle(left+266,49,style.HudWidth,style.HudHeight);
            var pos=style.Buttons(box,area);
            foreach(var (dx,dy) in new[]{(6,-7),(0,-8)}){
                using(var g=Graphics.FromImage(frame.Image)){
                    g.Clear(Color.Black);
                    foreach(var (x,y) in new[]{(5,5),(17,5),(29,5),(17,17),(5,29)})
                        g.FillRectangle(Brushes.White,left+(icon.X+x-4)*.5f+dx,(icon.Y+y-4)*.5f+dy,4.5f,4.5f);
                }
                frame.Select(CaptureMode.Raid);
                if(frame.PanelRegions()?.Length!=5 || frame.ShiftedHeader!=icon || frame.ShiftedOrigin!=left)
                    throw new Exception("Invalid shifted inventory fixture");
                var shift=frame.Shift;
                using(var g=Graphics.FromImage(frame.Image)){
                    g.TranslateTransform(pos.X,pos.Y);
                    var button=new Rectangle(0,0,94,30);
                    g.SetClip(button);
                    PaintAction(g,button,"End raid",false);
                }
                frame.Select(CaptureMode.Raid);
                if(frame.PanelRegions()?.Length!=5 || frame.Shift!=shift || frame.ShiftedHeader!=icon || frame.ShiftedOrigin!=left)
                    throw new Exception($"Toolbar changed inventory detection {width} {left} {dx},{dy} at {pos}");
            }
        }
        Console.WriteLine("PASS shifted inventory with raid controls on 16:9 and 32:9");
    }
    static void CheckHudDrag(){
        var desktop=new Rectangle(0,0,2560,1440);
        var tracker=new Rectangle(307,159,332,60);
        var style=new HudStyle{side="Left",counter=30};
        var toolbar=new Rectangle(style.Buttons(tracker,desktop),new Size(238,30));
        if(toolbar.IntersectsWith(PanelRecognition.Inventory))
            throw new Exception("Action strip masks inventory header at saved position: "+toolbar);
        if(toolbar.IntersectsWith(tracker) || HudPosition(tracker.Location,tracker.Size,desktop)!=tracker.Location)
            throw new Exception("Safe tracker position changed");
        foreach(var size in new[]{new Size(1280,720),new Size(1920,1080),new Size(2304,1440),
            desktop.Size,new Size(3840,2160),new Size(5120,1440)}){
            var area=new Rectangle(Point.Empty,size);
            var ratio=DisplayScale(size);
            int left=ViewLeft(size,ratio);
            var probes=new[]{PhysicalBounds(PanelRecognition.Inventory,ratio,new Point(left,0)),
                PhysicalBounds(PanelRecognition.Inventory,ratio,Point.Empty),
                PhysicalBounds(PanelRecognition.Grid,ratio,new Point(left,0))};
            foreach(var probe in probes)
            foreach(string side in HudStyle.Sides){
                style.side=side;
                for(int i=-400;i<=400;i+=20){
                    var at=HudPosition(new Point(probe.X+i,probe.Y-12),tracker.Size,area);
                    var box=new Rectangle(at,tracker.Size);
                    var buttons=new Rectangle(style.Buttons(box,area),toolbar.Size);
                    if(!area.Contains(box) || !area.Contains(buttons) || box.IntersectsWith(buttons) ||
                       Array.Exists(probes,p=>p.IntersectsWith(box) || p.IntersectsWith(buttons)))
                        throw new Exception($"Header covered {size} {side} {box} {buttons}");
                }
            }
        }
        Console.WriteLine("PASS 307,159 and safe HUD + toolbar placement across six displays and three button layouts");
        CheckShiftedHud();
        var before=File.Exists(positionFile)?File.ReadAllBytes(positionFile):null;
        try{
            File.Delete(positionFile);
            using var app=new Loot();
            using var hud=app.hud;
            using var actions=app.actions;
            var screen=Screen.PrimaryScreen.Bounds;
            var offset=new Point(24,12);
            using var timer=app.dragTimer;
            app.BeginMove(hud.Location+new Size(offset),IntPtr.Zero);
            for(int i=0;i<60;i++){
                // ScanTick temporarily clears inventoryOpen while awaiting the worker.
                app.inventoryOpen=i%3==2;
                var cursor=new Point(108+i*4,80+i*2);
                app.MoveCounter(cursor);
                var expected=HudPosition(cursor-new Size(offset),hud.Size,screen);
                if(!timer.Enabled || app.dragOffset!=offset || hud.Location!=expected || File.Exists(positionFile))
                    throw new Exception("Drag interrupted on movement "+i);
                if(app.moveAction.Location+new Size(actions.Location)!=new Point(expected.X+14,expected.Y+3))
                    throw new Exception("Move handle detached");
            }
            app.MoveCounter(new Point(screen.Right+200,screen.Bottom+200));
            if(hud.Right!=screen.Right || hud.Bottom!=screen.Bottom)throw new Exception("HUD left the screen");
            var final=hud.Location;
            app.MoveCounter(new Point(screen.Right+200,screen.Bottom+200),released:true);
            app.MoveCounter(Point.Empty);
            if(timer.Enabled || app.dragOffset!=null || hud.Location!=final || !File.Exists(positionFile))throw new Exception("Drag release");
            hud.Location=Point.Empty;
            hud.RestorePosition();
            if(hud.Location!=final)throw new Exception("Drag position not persisted");
            app.BeginMove(final+new Size(offset),new IntPtr(-1));
            app.TrackMove();
            if(timer.Enabled || app.dragOffset!=null || hud.Location!=final)throw new Exception("Drag survived focus loss");
            app.BeginMove(final+new Size(offset),IntPtr.Zero);
            app.ShowActions(false);
            if(timer.Enabled || app.dragOffset!=null)throw new Exception("Drag survived panel close");
            Console.WriteLine("PASS 60 HUD movements during pending scans, alignment, bounds, release, restore, focus loss and close");
        }finally{
            File.Delete(positionFile);
            if(before!=null)File.WriteAllBytes(positionFile,before);
        }
    }
}
