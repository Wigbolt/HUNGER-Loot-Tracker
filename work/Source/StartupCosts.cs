// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

partial class Loot {
    static long bootTick,bootBytes;
    Bitmap reservedExport;
    // Touch the destination on the existing warmup task. No live pixels are shared.
    static unsafe Bitmap PrepareExport(){
        var image=new Bitmap(2560,1440,PixelFormat.Format32bppArgb);
        try{
            var bits=image.LockBits(new Rectangle(Point.Empty,image.Size),ImageLockMode.WriteOnly,image.PixelFormat);
            try{new Span<byte>((void*)bits.Scan0,checked(bits.Stride*bits.Height)).Clear();}
            finally{image.UnlockBits(bits);}
            return image;
        }catch{image.Dispose();throw;}
    }
    void TakeSnapshot(Bitmap frame){
        if(last==null && reservedExport!=null){
            last=reservedExport;
            reservedExport=null;
        }
        CopySnapshot(frame,ref last);
    }
    static long PrivateBytes(){
        using var process=Process.GetCurrentProcess();
        return process.PrivateMemorySize64;
    }
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr handle,out long creation,out long exit,out long kernel,out long user);
    // Coarse Windows accounting, enabled only for controlled benchmark runs.
    static long ThreadCpu()=>Bench!=null && GetThreadTimes(GetCurrentThread(),out _,out _,out var k,out var u)?k+u:-1;
    static double CpuDelta(long start){
        long end=ThreadCpu();
        return start<0 || end<start?-1:(end-start)/10000d;
    }
}
