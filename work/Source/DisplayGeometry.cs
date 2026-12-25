// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
global using static DisplayGeometry;
using System;
using System.Drawing;

internal static class DisplayGeometry {
    internal static int ViewWidth(float ratio)=>(int)Math.Round(2560*ratio);
    internal static int ViewHeight(float ratio)=>(int)Math.Round(1440*ratio);
    internal static Rectangle PhysicalBounds(Rectangle area,float ratio,Point origin){
        if(ratio!=1){
            var r=CaptureBounds(area.X,area.Y,area.Width,area.Height,ratio);
            int Pixel(int x)=>(int)Math.Round(x*ratio);
            area=Rectangle.FromLTRB(Pixel(r.Left),Pixel(r.Top),Pixel(r.Right),Pixel(r.Bottom));
        }
        area.Offset(origin);
        return area;
    }
    // All recognition and slot coordinates use the original 1440p grid.
    internal static float DisplayScale(Size size)
    {
        // Below 5:4 the centered loot grid can extend past the normalized frame.
        if(size.Width<640 || size.Height<480 || size.Width*4<size.Height*5) return 0;
        return Math.Min(size.Width/2560f,size.Height/1440f);
    }
    internal static int ViewLeft(Size display,float ratio)
    {
        return Math.Max(0,(display.Width-ViewWidth(ratio))/2);
    }
    // The left loot panel is vertically centered. The right inventory stays top-aligned.
    internal static int ContainerOffset(Size display)
    {
        float ratio=DisplayScale(display);
        return ratio>0 ? (int)Math.Round((display.Height/ratio-1440)/2) : 0;
    }
    internal static Rectangle CaptureBounds(int x,int y,int width,int height,float ratio)
    {
        // Preserve the pixel phase of a full-frame resize for every cropped probe.
        int step=ratio==.9f ? 10 : 4;
        return Rectangle.FromLTRB(x/step*step,y/step*step,
            (x+width+step-1)/step*step,(y+height+step-1)/step*step);
    }
    internal static Point GridPoint(Point p,float ratio)
    {
        return new Point((int)Math.Floor(p.X/ratio),(int)Math.Floor(p.Y/ratio));
    }
}
