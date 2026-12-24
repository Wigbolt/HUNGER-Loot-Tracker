// SPDX-License-Identifier: GPL-3.0-only
using System.Drawing;
using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Owned by one dedicated capture thread. Create again after a display or session change.
internal sealed unsafe partial class Duplication : IDisposable
{
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(Guid* iid, nint* factory);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint adapter, uint type, nint software,
        uint flags, nint levels, uint count, uint sdk, nint* device, nint level, nint* context);

    [StructLayout(LayoutKind.Sequential)] struct OutputDesc
    {
        public fixed char Name[32];
        public int Left, Top, Right, Bottom, Attached, Rotation;
        public nint Monitor;
    }

    [StructLayout(LayoutKind.Sequential)] struct TextureDesc
    {
        public uint Width, Height, MipLevels, ArraySize, Format, Samples, Quality, Usage, BindFlags, CPUAccess, Misc;
    }

    [StructLayout(LayoutKind.Sequential)] struct FrameInfo
    {
        public long Presented, MouseUpdate;
        public uint Accumulated, Coalesced, Protected;
        public int X, Y, Visible;
        public uint Metadata, Shape;
    }

    [StructLayout(LayoutKind.Sequential)] struct Mapped
    {
        public byte* Address;
        public uint RowPitch, DepthPitch;
    }

    static nint Method(nint obj, int slot) => (*(nint**)obj)[slot];
    static void Check(int hr) { if(hr < 0) Marshal.ThrowExceptionForHR(hr); }
    static nint Query(nint obj, Guid iid)
    {
        nint result=0;
        Check(((delegate* unmanaged[Stdcall]<nint,Guid*,nint*,int>)Method(obj,0))(obj,&iid,&result));
        return result;
    }
    static void Drop(ref nint obj)
    {
        if(obj!=0) { Marshal.Release(obj); obj=0; }
    }

    nint device, context, dup, staging, fence;
    long lastPresentation;
    struct Clock {
        public nint Range,A,B;
        public long Presented;
        public int Pass;
        public void Close(){Drop(ref Range);Drop(ref A);Drop(ref B);}
    }
    Clock[] clocks;
    public readonly System.Collections.Generic.List<(long Presented,int Pass,double Ms)> Copies=new();
    [StructLayout(LayoutKind.Sequential)] struct ClockRange { public ulong Frequency;public int Disjoint; }
    nint MakeQuery(uint kind){
        ulong desc=kind;
        nint q=0;
        return ((delegate* unmanaged[Stdcall]<nint,ulong*,nint*,int>)Method(device,24))(device,&desc,&q)<0?0:q;
    }
    void EndQuery(nint q)=>((delegate* unmanaged[Stdcall]<nint,nint,void>)Method(context,28))(context,q);
    void ReadClock(ref Clock clock){
        // Never poll or flush. A missing/disjoint pair is not a zero-duration copy.
        ClockRange range=default;
        ulong start=0,end=0;
        var read=(delegate* unmanaged[Stdcall]<nint,nint,void*,uint,uint,int>)Method(context,29);
        int hr=read(context,clock.Range,&range,(uint)sizeof(ClockRange),1);
        if(hr==1)return;
        if(hr!=0 || range.Disjoint!=0 || range.Frequency==0 ||
           read(context,clock.A,&start,8,1)!=0 || read(context,clock.B,&end,8,1)!=0 || end<start){
            Stats.GpuSkipped++;
        }else{
            double ms=1000.0*(end-start)/range.Frequency;
            Copies.Add((clock.Presented,clock.Pass,ms));
            if(clock.Presented==Stats.Presented){
                Stats.GpuSamples++;
                Stats.GpuCopy+=ms;
            }
        }
        clock.Presented=0;
    }
    public struct CaptureStats {
        public long Presented,Gap;
        public uint Accumulated;
        public int Hr;
        public double Acquire,Query,Submit,Gpu,Map,Rows,Unmap,Probe,Drop,Release;
        public bool Event,Pending;
        public double MapMax,GpuCopy;
        public int GpuSamples,GpuSkipped;
    }
    public CaptureStats Stats;
    // Diagnostic only. Polling changes queue behaviour, so normal scans skip it.
    static readonly bool measureGpu=Environment.GetEnvironmentVariable("LOOT_GPU_QUERY")=="1";
    readonly Size size;
    const int NotFound=unchecked((int)0x887A0002), Timeout=unchecked((int)0x887A0027);
    public enum Status { Copied, Unchanged, PointerOnly, Protected }

    public Duplication(Size size)
    {
        this.size=size;
        try { Adapter=WithPrimary(size,Open); }
        catch { Dispose(); throw; }
    }

    [StructLayout(LayoutKind.Sequential)] struct AdapterDesc {
        public fixed char Name[128];
        public uint Vendor,Device,Subsystem,Revision;
        public nuint DedicatedVideo,DedicatedSystem,Shared;
        public long Luid;
    }
    public string Adapter {get;}
    internal static string WithPrimary(Size size,Action<nint,nint> open,string expected=null)
    {
        nint factory=0, adapter=0, output=0, output1=0;
        try {
            Guid iid=new("770aae78-f26f-4dba-a829-253c83d1b387");
            Check(CreateDXGIFactory1(&iid,&factory));
            for(uint a=0;;a++) {
                int hr=((delegate* unmanaged[Stdcall]<nint,uint,nint*,int>)Method(factory,12))(factory,a,&adapter);
                if(hr==NotFound) throw new NotSupportedException("No matching primary output");
                Check(hr);
                for(uint o=0;;o++) {
                    hr=((delegate* unmanaged[Stdcall]<nint,uint,nint*,int>)Method(adapter,7))(adapter,o,&output);
                    if(hr==NotFound) break;
                    Check(hr);
                    OutputDesc info;
                    Check(((delegate* unmanaged[Stdcall]<nint,OutputDesc*,int>)Method(output,7))(output,&info));
                    if(info.Attached!=0 && info.Left==0 && info.Top==0 &&
                       (size.IsEmpty || (info.Right==size.Width && info.Bottom==size.Height && info.Rotation==1))) {
                        output1=Query(output,new Guid("00cddea8-939b-4b83-a340-a685226666cc"));
                        AdapterDesc desc=default;
                        // IDXGIAdapter::GetDesc. The LUID identifies the same GPU across both devices.
                        Check(((delegate* unmanaged[Stdcall]<nint,AdapterDesc*,int>)Method(adapter,8))(adapter,&desc));
                        string id=$"{desc.Vendor:X4}:{desc.Device:X4}/{desc.Luid:X16}";
                        if(expected==null || expected==id)open(adapter,output1);
                        return id;
                    }
                    Drop(ref output);
                }
                Drop(ref adapter);
            }
        }
        finally { Drop(ref output1); Drop(ref output); Drop(ref adapter); Drop(ref factory); }
    }

    void Open(nint adapter,nint output)
    {
        nint d=0,c=0,s=0,duplication=0;
        if(device==0){
            Check(D3D11CreateDevice(adapter,0,0,0x20,0,0,7,&d,0,&c));
            device=d; context=c;
        }else d=device;
        Check(((delegate* unmanaged[Stdcall]<nint,nint,nint*,int>)Method(output,22))(output,d,&duplication));
        dup=duplication;
        var desc=new TextureDesc { Width=(uint)size.Width,Height=(uint)size.Height,MipLevels=1,
            ArraySize=1,Format=87,Samples=1,Usage=3,CPUAccess=0x20000 };
        Check(((delegate* unmanaged[Stdcall]<nint,TextureDesc*,nint,nint*,int>)Method(d,5))(d,&desc,0,&s));
        staging=s;
        if(Environment.GetEnvironmentVariable("LOOT_GPU_TIMESTAMPS")=="1"){
            clocks=new Clock[6];
            foreach(ref var clock in clocks.AsSpan()){
                clock=new Clock{Range=MakeQuery(3),A=MakeQuery(2),B=MakeQuery(2)};
                if(clock.Range==0 || clock.A==0 || clock.B==0)clock.Close();
            }
        }else if(measureGpu)fence=MakeQuery(0);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Box { public uint Left,Top,Front,Right,Bottom,Back; }

    public Status Capture(Span<int> destination,uint timeoutMs=0,Rectangle[] regions=null,Func<Rectangle[]> panelRegions=null,Rectangle[] predicted=null,bool excludedPrices=false)
    {
        Copies.Clear();
        Maps=Bytes=0;
        Stats=default;
        ObjectDisposedException.ThrowIf(dup==0,this);
        if(destination.Length < checked(size.Width*size.Height)) throw new ArgumentException("Short frame");
        FrameInfo frame;
        nint resource=0,texture=0;
        long begin=Stopwatch.GetTimestamp();
        int hr=((delegate* unmanaged[Stdcall]<nint,uint,FrameInfo*,nint*,int>)Method(dup,8))(dup,timeoutMs,&frame,&resource);
        Stats.Acquire=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        Stats.Hr=hr;
        if(hr==Timeout) return Status.Unchanged;
        Check(hr);
        try {
            Stats.Presented=frame.Presented;
            Stats.Accumulated=frame.Accumulated;
            if(frame.Presented>0){
                Stats.Gap=lastPresentation==0?0:frame.Presented-lastPresentation;
                lastPresentation=frame.Presented;
            }
            // Windows flags the whole desktop even when only our own price layer
            // was excluded. The delivered texture already has OS masking applied.
            if(frame.Protected!=0 && !excludedPrices) return Status.Protected;
            if(frame.Presented==0) return Status.PointerOnly;
            begin=Stopwatch.GetTimestamp();
            texture=Query(resource,new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"));
            TextureDesc src;
            ((delegate* unmanaged[Stdcall]<nint,TextureDesc*,void>)Method(texture,10))(texture,&src);
            Stats.Query=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            if(src.Width!=size.Width || src.Height!=size.Height || src.Format!=87 || src.Samples!=1 || src.ArraySize!=1 || src.MipLevels!=1)
                throw new NotSupportedException("Output geometry or format changed");
            ReadTexture(texture,destination,regions,predicted);
            // Keep the frame acquired until panel detection and the optional second copy finish.
            begin=Stopwatch.GetTimestamp();
            var panel=regions==null?null:panelRegions?.Invoke();
            Stats.Probe=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            if(panel is { Length: >0 })ReadTexture(texture,destination,panel);
            return Status.Copied;
        } finally {
            begin=Stopwatch.GetTimestamp();
            Drop(ref texture); Drop(ref resource);
            Stats.Drop=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            begin=Stopwatch.GetTimestamp();
            int release=((delegate* unmanaged[Stdcall]<nint,int>)Method(dup,14))(dup);
            Stats.Release=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            Check(release);
        }
    }

    static void CopyRegions(nint context,nint staging,nint texture,Size size,Rectangle[] regions)
    {
        if(regions==null){
            ((delegate* unmanaged[Stdcall]<nint,nint,nint,void>)Method(context,47))(context,staging,texture);
        }else{
            var bounds=new Rectangle(Point.Empty,size);
            foreach(var r in regions){
                if(r.Width<=0 || r.Height<=0 || r.Width>size.Width || r.Height>size.Height ||
                   r.X>size.Width-r.Width || r.Y>size.Height-r.Height || !bounds.Contains(r))
                    throw new ArgumentOutOfRangeException(nameof(regions));
                var box=new Box{Left=(uint)r.Left,Top=(uint)r.Top,Right=(uint)r.Right,Bottom=(uint)r.Bottom,Back=1};
                // ID3D11DeviceContext::CopySubresourceRegion, identical source/destination offsets.
                ((delegate* unmanaged[Stdcall]<nint,nint,uint,uint,uint,uint,nint,uint,Box*,void>)
                    Method(context,46))(context,staging,0,box.Left,box.Top,0,texture,0,&box);
            }
        }
    }
    void MeasureCompletion(){
        if(fence==0)return;
        long begin=Stopwatch.GetTimestamp();
        Stats.Event=true;
        ((delegate* unmanaged[Stdcall]<nint,nint,void>)Method(context,28))(context,fence);
        var poll=(delegate* unmanaged[Stdcall]<nint,nint,nint,uint,uint,int>)Method(context,29);
        int hr=poll(context,fence,0,0,0);
        while(hr==1 && Stopwatch.GetElapsedTime(begin).TotalMilliseconds<4){
            System.Threading.Thread.Yield();
            hr=poll(context,fence,0,0,1);
        }
        Stats.Pending|=hr!=0;
        Stats.Gpu+=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
    }
    public int Maps {get;private set;}
    public int Bytes {get;private set;}
    void ReadTexture(nint texture,Span<int> destination,Rectangle[] regions,Rectangle[] predicted=null)
    {
        int slot=-1;
        if(clocks!=null){
            slot=Array.FindIndex(clocks,c=>c.Presented==0 && c.Range!=0);
            if(slot>=0){
                ref Clock c=ref clocks[slot];
                c.Presented=Stats.Presented;
                c.Pass=Maps+1;
                ((delegate* unmanaged[Stdcall]<nint,nint,void>)Method(context,27))(context,c.Range);
                EndQuery(c.A);
            }else Stats.GpuSkipped++;
        }
        long submit=Stopwatch.GetTimestamp();
        CopyRegions(context,staging,texture,size,regions);
        if(predicted!=null)CopyRegions(context,staging,texture,size,predicted);
        Stats.Submit+=Stopwatch.GetElapsedTime(submit).TotalMilliseconds;
        if(slot>=0){EndQuery(clocks[slot].B);EndQuery(clocks[slot].Range);}
        MeasureCompletion();
        Maps++;
        Mapped mapped;
        long begin=Stopwatch.GetTimestamp();
        Check(((delegate* unmanaged[Stdcall]<nint,nint,uint,uint,uint,Mapped*,int>)Method(context,14))(context,staging,0,1,0,&mapped));
        double mappedMs=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        Stats.Map+=mappedMs;
        Stats.MapMax=Math.Max(Stats.MapMax,mappedMs);
        begin=Stopwatch.GetTimestamp();
        try {
            if(mapped.RowPitch<size.Width*4) throw new InvalidDataException("Short GPU row");
            if(regions==null)CopyRows(mapped,destination,new Rectangle(Point.Empty,size));
            else foreach(var r in regions)CopyRows(mapped,destination,r);
            if(predicted!=null)foreach(var r in predicted)CopyRows(mapped,destination,r);
            Stats.Rows+=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        } finally {
            begin=Stopwatch.GetTimestamp();
            ((delegate* unmanaged[Stdcall]<nint,nint,uint,void>)Method(context,15))(context,staging,0);
            Stats.Unmap+=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            if(clocks!=null)foreach(ref var clock in clocks.AsSpan())
                if(clock.Presented!=0)ReadClock(ref clock);
        }
    }

    void CopyRows(Mapped mapped,Span<int> destination,Rectangle r)
    {
        Bytes+=r.Width*r.Height*4;
        for(int y=r.Top;y<r.Bottom;y++)
            new ReadOnlySpan<int>(mapped.Address+y*mapped.RowPitch+r.Left*4,r.Width)
                .CopyTo(destination.Slice(y*size.Width+r.Left,r.Width));
    }

    // Keep only the device/context on their owning thread. No duplication
    // session, staging texture or timestamp may survive a long focus gap.
    internal bool Paused=>dup==0 && device!=0;
    internal void Pause()
    {
        if(clocks!=null)foreach(ref var clock in clocks.AsSpan())clock.Close();
        clocks=null;
        lastPresentation=0;
        Drop(ref fence); Drop(ref staging); Drop(ref dup);
    }
    internal bool TryResume(){
        if(!Paused)return false;
        try{
            if(((delegate* unmanaged[Stdcall]<nint,int>)Method(device,39))(device)>=0 &&
               WithPrimary(size,Open,Adapter)==Adapter)return true;
        }catch(COMException){ /* Retry once with a fresh device. */ }
        Dispose();
        return false;
    }
    public void Dispose()
    {
        Pause();
        Drop(ref context); Drop(ref device);
    }
}
