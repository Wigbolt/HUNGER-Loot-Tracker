// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Runtime.InteropServices;

partial class Loot {
    // DEVMODEW fields needed for ENUM_CURRENT_SETTINGS, in physical pixels.
    [StructLayout(LayoutKind.Explicit,Size=220)]
    struct DesktopMode {
        [FieldOffset(68)] public ushort size;
        [FieldOffset(172)] public int width;
        [FieldOffset(176)] public int height;
        [FieldOffset(184)] public int frequency;
    }
    [DllImport("user32.dll",ExactSpelling=true)]
    static extern bool EnumDisplaySettingsW(nint device,int index,ref DesktopMode mode);
    [DllImport("user32.dll")]
    static extern nint MonitorFromPoint(Point point,uint flags);
    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(nint monitor,int type,out uint x,out uint y);

    static string DisplayTiming(){
        var mode=new DesktopMode{size=220};
        string hz=EnumDisplaySettingsW(0,-1,ref mode) && mode.frequency>1?mode.frequency.ToString():"unknown";
        // A refresh rate or DXGI tearing support does not establish active VRR.
        string vrr=Environment.GetEnvironmentVariable("LOOT_VRR") switch {
            "on"=>"user-on","off"=>"user-off",_=>"unknown"
        };
        return $"refreshHz={hz} vrr={vrr}";
    }
    nint preparedWindow;
    uint monitorDpi,preparedDpi;
    bool displayDirty;
    long nextDisplayCheck;
    Size physicalPixels;
    Size lastDesktopSize;
    nint lastDisplayCheckWindow;
    Point missPoint;
    string missArea;
    long missSince,nextMiss;
    void LogHoverMiss(string area,Point cursor){
        long now=Environment.TickCount64;
        if(area!=missArea || Math.Abs(cursor.X-missPoint.X)>12 || Math.Abs(cursor.Y-missPoint.Y)>12){
            missPoint=cursor;
            missArea=area;
            missSince=now;
        }else if(now-missSince>=450 && now>=nextMiss){
            nextMiss=now+3000;
            WriteLog($"HOVER MISS area={area} cursor={cursor} scale={scale} dpi={preparedDpi} offset={gridOffset} titlePending={titleWork?.IsCompleted==false}");
        }
    }
    bool LayoutChanged(Size size,nint window,uint dpi)=>
        displayDirty || size!=preparedDisplay || window!=preparedWindow || dpi!=preparedDpi;

    bool PhysicalDisplayMatches(Size size){
        long now=Environment.TickCount64;
        if(now>=nextDisplayCheck || size!=lastDesktopSize || gameWindow!=lastDisplayCheckWindow){
            lastDesktopSize=size;
            lastDisplayCheckWindow=gameWindow;
            nextDisplayCheck=now+1000;
            var mode=new DesktopMode{size=(ushort)Marshal.SizeOf<DesktopMode>()};
            var actual=EnumDisplaySettingsW(0,-1,ref mode)?new Size(mode.width,mode.height):Size.Empty;
            if(actual!=physicalPixels || (size!=preparedDisplay && !displayDirty))
                WriteLog($"DISPLAY desktop={size} physical={actual}");
            physicalPixels=actual;
            if(GetDpiForMonitor(MonitorFromPoint(Point.Empty,1),0,out var dpi,out _)==0)monitorDpi=dpi;
        }
        // Never apply the Windows scaling percentage a second time.
        return physicalPixels.IsEmpty || size==physicalPixels;
    }
    void ResetDisplayReads(){
        generation++;
        arrival?.InterruptHud();
        scanner?.Invalidate(true);
        matches.Clear();
        gridOffset=Point.Empty;
        ForgetTitle();
        lastHubItem=stashItem=null;
        missArea=null;
        pendingTitleLoot=null;
        ForgetBoxMove();
        resultSequence.Clear();
        pendingCapacity="";
        hover.Clear();
        DismissPrices();
        FreeTiles();
        lastLayout=0;
        candidate="";
    }
}
