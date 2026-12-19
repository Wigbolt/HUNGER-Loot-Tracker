// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;

partial class Loot
{
    // All recognition and slot coordinates use the original 1440p grid.
    static float DisplayScale(Size size)
    {
        // Below 5:4 the centered loot grid can extend past the normalized frame.
        if(size.Width<640 || size.Height<480 || size.Width*4<size.Height*5) return 0;
        return Math.Min(size.Width/2560f,size.Height/1440f);
    }
    static int ViewLeft(Size display,float ratio)
    {
        return Math.Max(0,(display.Width-(int)Math.Round(2560*ratio))/2);
    }
    // The left loot panel is vertically centered. The right inventory stays top-aligned.
    static int ContainerOffset(Size display)
    {
        float ratio=DisplayScale(display);
        return ratio>0 ? (int)Math.Round((display.Height/ratio-1440)/2) : 0;
    }
    static Rectangle CaptureBounds(int x,int y,int width,int height,float ratio)
    {
        // Preserve the pixel phase of a full-frame resize for every cropped probe.
        int step=ratio==.9f ? 10 : 4;
        return Rectangle.FromLTRB(x/step*step,y/step*step,
            (x+width+step-1)/step*step,(y+height+step-1)/step*step);
    }
    static Point GridPoint(Point p,float ratio)
    {
        return new Point((int)Math.Floor(p.X/ratio),(int)Math.Floor(p.Y/ratio));
    }
}
