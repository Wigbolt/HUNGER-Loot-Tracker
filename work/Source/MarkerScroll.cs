// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    // Listen only while item markers or the F4 map can be visible. No legacy suppression,
    // input injection or mouse hook. The game still receives the wheel.
    [StructLayout(LayoutKind.Sequential)]
    struct WheelDevice {
        public ushort Page,Usage;
        public uint Flags;
        public IntPtr Target;
    }
    [DllImport("user32.dll")]
    static extern bool RegisterRawInputDevices(ref WheelDevice device,uint count,uint size);
    [DllImport("user32.dll")]
    static extern unsafe uint GetRawInputData(IntPtr handle,uint command,byte* buffer,ref uint size,uint header);
    bool wheelListening,stashBeforeCapture;
    long marksResume;
    bool MarkersPaused=>Environment.TickCount64<marksResume;
    void ListenForWheel(bool enable){
        if(enable!=wheelListening && (!enable || IsHandleCreated)){
            var mouse=new WheelDevice{Page=1,Usage=2,Flags=enable?0x100u:1u,Target=enable?Handle:IntPtr.Zero};
            if(RegisterRawInputDevices(ref mouse,1,(uint)Marshal.SizeOf<WheelDevice>()))wheelListening=enable;
        }
    }
    unsafe void ReadMarkerWheel(IntPtr handle){
        uint header=(uint)(8+2*IntPtr.Size);
        uint size=64;
        byte* data=stackalloc byte[64];
        uint received=GetRawInputData(handle,0x10000003,data,ref size,header);
        if(received==uint.MaxValue || received<header+8 || *(uint*)data!=0 ||
            (*(ushort*)(data+header+4)&0xc00)==0)return;
        if(gameWindow==IntPtr.Zero || GetForegroundWindow()!=gameWindow || !HungerFocused(gameWindow))return;
        var pointer=Cursor.Position;
        if(questLayer?.ScrollCard(pointer)==true || !WheelMovesMarkers(stashVisible || scanning && stashBeforeCapture,PanelCursor(pointer)))return;
        PauseMarkers(Environment.TickCount64);
    }
    static bool WheelMovesMarkers(bool stash,Point pointer)=>!stash || pointer.X<1280;
    void PauseMarkers(long now){
        markedShelf=null;
        stashItem=null;
        marksResume=now+180;
        questLayer?.Clear();
        storageMarks?.Hide();
        // An analysis already in flight belongs to the old viewport.
        if(storageWork!=null && workEpoch==storageEpoch)storageEpoch++;
        storageRequestedAt=0;
        nextStorage=marksResume;
        lastHubItem=null;
    }
}
