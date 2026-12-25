// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

partial class Loot {
    // One copy per hover sample instead of thousands of GDI+ GetPixel calls.
    // The full-size scanner has its own independent, 2560-stride pixel buffer.
    readonly ref struct HoverPixels {
        [ThreadStatic] static Bitmap active;
        [ThreadStatic] static int[] pixels;
        [ThreadStatic] static int width,height;
        readonly bool owner;

        public HoverPixels(Bitmap tile){
            if(active!=null || tile.Width>222 || tile.Height>216 ||
                tile.PixelFormat!=PixelFormat.Format32bppArgb)return;
            width=tile.Width;
            height=tile.Height;
            pixels??=new int[222*216];
            var bits=tile.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,tile.PixelFormat);
            try{
                if(bits.Stride!=width*4)return;
                Marshal.Copy(bits.Scan0,pixels,0,width*height);
            }finally{tile.UnlockBits(bits);}
            active=tile;
            owner=true;
        }
        public void Dispose(){if(owner)active=null;}
        public static int Read(Bitmap tile,int x,int y)=>
            ReferenceEquals(tile,active) && active!=null && (uint)x<(uint)width && (uint)y<(uint)height
                ?pixels[y*width+x]:tile.GetPixel(x,y).ToArgb();
    }
}
