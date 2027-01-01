// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

partial class Loot {
    internal static void CheckFalseGrid(string scenery,string lootPanel){
        using var background=new Bitmap(scenery);
        using var control=new Bitmap(lootPanel);
        if(background.Size!=new Size(2560,720) || control.Size!=background.Size)
            throw new InvalidDataException("Expected two native 32:9 fixtures at 2560x720.");
        Init();
        scale=DisplayScale(background.Size);
        viewLeft=ViewLeft(background.Size,scale);
        const CaptureMode mode=CaptureMode.Raid;
        using var screen=new WideFrame(background.Size,mode);
        using var scanner=new Scanner();
        using var frame=new Bitmap(2560,1440){Tag=background.Size};
        var icon=PanelRecognition.Grid;
        var crop=PhysicalBounds(PanelRecognition.Search(icon,scale),scale,new Point(viewLeft,0));
        int version=0;
        Reading bag=null;
        List<TagPrice> labels=null;

        // Only exercise the ownership decision. Skip the form constructor, logging and startup.
        var app=(Loot)RuntimeHelpers.GetUninitializedObject(typeof(Loot));
        GC.SuppressFinalize(app);
        using var noHover=new CheckBox();
        typeof(Loot).GetField(nameof(hoverEnabled),BindingFlags.Instance|BindingFlags.NonPublic)
            .SetValue(app,noHover);

        void Check(Bitmap source,Point delta,bool cover,bool ongoing){
            bool positive=source==control;
            string id=$"offset={delta} covered={cover} ongoing={ongoing}";
            using(var g=Graphics.FromImage(screen.Image)){
                g.DrawImageUnscaled(source,0,0);
                if(!delta.IsEmpty){
                    var src=crop;
                    src.Offset(-delta.X,-delta.Y);
                    g.DrawImage(source,crop,src,GraphicsUnit.Pixel);
                    if(cover)g.FillRectangle(Brushes.Black,viewLeft+icon.X/2+delta.X,icon.Y/2+delta.Y,1,icon.Height/2);
                }
            }
            screen.Select(mode);
            var regions=screen.PanelRegions(default,ongoing);
            if(!positive && delta.IsEmpty){
                if(regions!=null)throw new Exception("Unshifted scenery opened a panel.");
                return;
            }
            if(regions?.Length!=5 || !screen.Shift.IsEmpty)throw new Exception($"Unexpected panel path {id}");
            using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.Black);
                foreach(var r in regions){
                    var dst=new RectangleF((r.X-viewLeft)/scale,r.Y/scale,r.Width/scale,r.Height/scale);
                    if(!screen.TryScalePanel(g,r,dst))throw new Exception($"Uncovered tile {id}");
                }
            }
            var result=scanner.Read(frame,false,++version,knownCapacity:ongoing?5:0).GetAwaiter().GetResult();
            CachePixels(frame);
            if(!Header(frame,icon.X,icon.Y) || Header(frame,88,168) || result==null || result.FromPouch)
                throw new Exception($"Expected the grid header to reach the worker {id}");
            var reading=result.Reading;
            var tags=Inspect(frame,ongoing?new List<TagPrice>(labels):null,cursor:new Point(-1,-1));
            bool opening=ContainerStartGrid(frame,reading);
            if(positive){
                if(!opening || reading.capacity!=5 || reading.slots.Count!=1 || tags.Count!=1)
                    throw new Exception("Positive control did not produce a valid bag and price.");
                bag=reading;
                labels=tags;
                return;
            }
            if(opening || reading.valid || reading.capacity!=0 || reading.slots.Count!=0 ||
               reading.equipped.Count!=0 || tags.Count!=0 || PouchAnchor(frame,1314,139,ongoing))
                throw new Exception($"Scenery produced a reading or price {id}");
            var prior=data=ongoing?bag:null;
            var slot=bag.slots[0];
            var count=slot.count;
            app.start=ongoing?new():null;
            app.acceptedCapacity=ongoing?5:0;
            app.loot=app.confirmedLoot=ongoing?137:0;
            app.candidate="pending";
            app.hoverGrid="";
            app.Live(frame,result);
            if(data!=prior || bag.slots.Count!=1 || bag.slots[0]!=slot || slot.count!=count ||
               app.candidate!="" || app.acceptedCapacity!=(ongoing?5:0) ||
               (ongoing && !app.hoverGrid.StartsWith("container rejected=")) ||
               app.loot!=(ongoing?137:0) || app.confirmedLoot!=app.loot || (app.start!=null)!=ongoing)
                throw new Exception($"Scenery changed ownership, baseline or loot {id}");
            Console.WriteLine($"PASS {id} {result.Label}, tags={tags.Count}, loot={app.loot}");
        }
        Check(control,Point.Empty,false,false);
        Console.WriteLine("PASS control with one item, five slots and one price");
        Check(background,Point.Empty,false,false);
        Console.WriteLine("PASS unshifted scenery without panel");
        foreach(int dx in new[]{-8,-7})
            foreach(bool cover in new[]{false,true})
                foreach(bool ongoing in new[]{false,true})Check(background,new Point(dx,3),cover,ongoing);
    }
}
