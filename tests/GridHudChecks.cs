// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;

partial class Loot {
    internal static void CheckGridHud(string scene,string loot){
        using var scenery=new Bitmap(scene);
        using var panel=new Bitmap(loot);
        if(scenery.Size!=new Size(2560,720) || panel.Size!=scenery.Size)
            throw new InvalidDataException("Expected 2560x720 fixtures.");
        Init();
        scale=DisplayScale(panel.Size);
        viewLeft=ViewLeft(panel.Size,scale);
        using var source=new WideFrame(panel.Size,CaptureMode.Raid);
        using var scanner=new Scanner();
        using var frame=new Bitmap(2560,1440){Tag=panel.Size};
        var origin=new Point(viewLeft,0);
        var icon=PanelRecognition.Grid;
        var crop=PhysicalBounds(PanelRecognition.Search(icon,scale),scale,origin);
        int version=0,failures=0;
        void Check(int dx,bool cover){
            bool real=dx==0;
            using(var g=Graphics.FromImage(source.Image)){
                g.DrawImageUnscaled(real?panel:scenery,0,0);
                if(!real){
                    var src=crop;
                    src.Offset(-dx,-3);
                    g.DrawImage(scenery,crop,src,GraphicsUnit.Pixel);
                    if(cover)g.FillRectangle(Brushes.Black,viewLeft+icon.X/2+dx,icon.Y/2+3,1,icon.Height/2);
                }else if(cover)g.FillRectangle(Brushes.Black,PhysicalBounds(PanelRecognition.Pouch,scale,origin));
            }
            source.Select(CaptureMode.Raid);
            var regions=source.PanelRegions();
            if(regions?.Length!=5 || !source.Shift.IsEmpty)throw new Exception("Expected a direct panel");
            bool wait=DeferGridHud(source,viewLeft,1,false);
            if(DeferGridHud(source,viewLeft,0,false) || DeferGridHud(source,viewLeft,2,false) ||
               DeferGridHud(source,viewLeft,3,true) || DeferGridHud(source,viewLeft,3,false)!=wait)
                throw new Exception("HUD modes changed");
            bool Visible(bool container,int mode=1,bool focused=true)=>OverlayPolicy.Visible(
                new(false,container),mode,focused,true,true,false,false);
            bool early=Visible(!wait);
            using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.Black);
                // The first region contains the loot slots on the left.
                for(int i=early || wait?0:1;i<regions.Length;i++){
                    var r=regions[i];
                    var dst=new RectangleF((r.X-viewLeft)/scale,r.Y/scale,r.Width/scale,r.Height/scale);
                    if(!source.TryScalePanel(g,r,dst))throw new Exception("Uncovered tile");
                }
            }
            var read=scanner.Read(frame,false,++version).GetAwaiter().GetResult();
            if(!Header(frame,icon.X,icon.Y) || read==null || read.FromPouch ||
               ContainerStartGrid(frame,read.Reading)!=real)throw new Exception("Unexpected grid fixture");
            bool shown=early || (wait && ConfirmGridHud(true,read,frame) && Visible(true));
            var tags=Inspect(frame,cursor:new Point(-1,-1));
            if(tags.Count!=(real?1:0))throw new Exception("Lost first price");
            if(early!=(real && !cover) || shown!=real || !Visible(false,0) || Visible(true,2) ||
               Visible(shown,1,false) || Visible(false))failures++;
            Console.WriteLine($"dx={dx} covered={cover} early={early} sameScan={shown} labels={tags.Count}");
        }
        if(DeferGridHud(null,0,1,false) || !ConfirmGridHud(false,null,frame) || ConfirmGridHud(true,null,frame))
            throw new Exception("Fallback or pouch-only decision changed");
        foreach(var dx in new[]{-8,-7,0})foreach(bool cover in new[]{false,true})Check(dx,cover);
        if(failures!=0)throw new Exception($"Unexpected HUD decisions: {failures}");
    }
}
