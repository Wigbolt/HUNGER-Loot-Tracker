// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    static int SnapAxis(int value,int min,int max)
    {
        int center=min+(max-min)/2;
        if(value<=min+10) return min;
        if(value>=max-10) return max;
        return Math.Abs(value-center)<=10 ? center : value;
    }
    static Point HudPosition(Point p,Size size,Rectangle screen)
    {
        return new Point(SnapAxis(p.X,screen.Left,screen.Right-size.Width),
                         SnapAxis(p.Y,screen.Top,screen.Bottom-size.Height));
    }
    void MoveCounter(Point cursor)
    {
        if(!dragOffset.HasValue) return;
        hud.Location=HudPosition(cursor-new Size(dragOffset.Value),hud.Size,Screen.PrimaryScreen.Bounds);
        ShowActions(inventoryOpen);
        if(gain.Visible) gain.Align(hud);
    }
    void EndMove()
    {
        if(!dragOffset.HasValue) return;
        dragOffset=null;
        moveAction.Capture=false;
        hud.SavePosition();
    }
    void ToggleFrame()
    {
        var next=HudStyle.Parse(hud.style.Encode());
        next.frame=!next.frame;
        hud.style=gain.style=next;
        hud.Invalidate();
        moveAction.active=next.frame;
        moveAction.Invalidate();
        eyeAction.active=next.frame;
        eyeAction.Invalidate();
        try { SaveStyle(next); }
        catch(Exception ex) { WriteLog("HUD frame preference could not be saved: "+ex.Message); }
    }
    void PrepareActions(){
        // Create one hidden HWND before the timer starts, without activating it.
        long begin=System.Diagnostics.Stopwatch.GetTimestamp();
        _=actions.Handle;
        long host=System.Diagnostics.Stopwatch.GetTimestamp();
        LayoutActions(true);
        long layout=System.Diagnostics.Stopwatch.GetTimestamp();
        inventoryLog.Add(FormattableString.Invariant($"actionWarmQpc={begin} hostHandleMs={System.Diagnostics.Stopwatch.GetElapsedTime(begin,host).TotalMilliseconds:F4} layoutMs={System.Diagnostics.Stopwatch.GetElapsedTime(host,layout).TotalMilliseconds:F4} childHandles=0"));
    }
    void ShowActions(bool open)
    {
        using var actionTiming=new Measure(Stage.Actions);
        if(open && !ending && hud.locked && !overlayEnabled)
            using(new Measure(Stage.Restore))restoreAction.Place("Show overlay",hud.Left+(hud.Width-restoreAction.Width)/2,hud.Top+(hud.Height-restoreAction.Height)/2);
        else if(restoreAction.Visible) restoreAction.Hide();
        bool full=start!=null;
        if(!OverlayPolicy.Actions(open,ending,overlayEnabled,hud.Visible,hud.locked,full,!full && open && AwaitingSpawn)){
            EndMove();
            if(actions.Visible)using(new Measure(Stage.Host))actions.Hide();
            return;
        }
        if(!full)EndMove();
        using(new Measure(Stage.Layout))LayoutActions(full);
        if(!actions.Visible)using(new Measure(Stage.Host))actions.Show();
    }
    void LayoutActions(bool full){
        if (eyeAction.active!=hud.style.frame) { eyeAction.active=hud.style.frame; eyeAction.Invalidate(); }
        if (moveAction.active!=hud.style.frame) { moveAction.active=hud.style.frame; moveAction.Invalidate(); }
        var pos=hud.style.Buttons(hud.Bounds,Screen.PrimaryScreen.Bounds);
        var layout=(hud.Bounds,pos,full,reported);
        if(actionLayout!=layout){
            if(actionLayout is { } old && old.Item3!=full)actions.CancelPress();
            var bounds=new Rectangle(pos,full?new Size(238,30):resetAction.Size);
            if(full)bounds=Rectangle.Union(bounds,new Rectangle(hud.Left+14,hud.Top+3,hud.Width-28,22));
            actions.SuspendLayout();
            try {
                int x=pos.X-bounds.X,y=pos.Y-bounds.Y;
                using(new Measure(Stage.Move))moveAction.Arrange("Drag to move HUD",hud.Left+14-bounds.X,hud.Top+3-bounds.Y,full);
                using(new Measure(Stage.Eye))eyeAction.Arrange("Toggle coin frame",hud.Right-eyeAction.Width-14-bounds.X,hud.Top+3-bounds.Y,full);
                using(new Measure(Stage.Finish))finishAction.Arrange(reported?"View report":"End raid",x,y,full);
                using(new Measure(Stage.Reset))resetAction.Arrange("New run",full?x+100:x,y,true);
                using(new Measure(Stage.Hide))hideAction.Arrange("Hide",x+184,y,full);
                // Only button pixels belong to the window. All gaps pass through to the game.
                var geometry=(resetAction.Location,moveAction.Location,eyeAction.Location,full);
                if(actionShape!=geometry){
                    var shape=new Region(resetAction.Bounds);
                    if(full){
                        shape.Union(moveAction.Bounds);
                        shape.Union(eyeAction.Bounds);
                        shape.Union(finishAction.Bounds);
                        shape.Union(hideAction.Bounds);
                    }
                    using(new Measure(Stage.Region))actions.Region=shape;
                    actionShape=geometry;
                }
                if(actions.Bounds!=bounds)using(new Measure(Stage.Bounds))actions.Bounds=bounds;
                actionLayout=layout;
            } finally {actions.ResumeLayout(false);}
        }
    }
    void RaidClick(bool finish)
    {
        if (ending || !inventoryOpen || !hud.Visible || !hud.locked ||
            GetForegroundWindow()!=gameWindow || !Probe(88,168)) return;
        ShowActions(false);
        if (finish) SaveReport();
        else ResetRun();
    }
}
