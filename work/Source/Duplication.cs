// SPDX-License-Identifier: GPL-3.0-only
using System.Drawing;
using System;
using System.IO;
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

    nint device, context, dup, staging;
    readonly Size size;
    const int NotFound=unchecked((int)0x887A0002), Timeout=unchecked((int)0x887A0027);
    public enum Status { Copied, Unchanged, PointerOnly, Protected }

    public Duplication(Size size)
    {
        this.size=size;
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
                       info.Right==size.Width && info.Bottom==size.Height && info.Rotation==1) {
                        output1=Query(output,new Guid("00cddea8-939b-4b83-a340-a685226666cc"));
                        Open(adapter,output1);
                        return;
                    }
                    Drop(ref output);
                }
                Drop(ref adapter);
            }
        } catch { Dispose(); throw; }
        finally { Drop(ref output1); Drop(ref output); Drop(ref adapter); Drop(ref factory); }
    }

    void Open(nint adapter,nint output)
    {
        nint d=0,c=0,s=0,duplication=0;
        Check(D3D11CreateDevice(adapter,0,0,0x20,0,0,7,&d,0,&c));
        device=d; context=c;
        Check(((delegate* unmanaged[Stdcall]<nint,nint,nint*,int>)Method(output,22))(output,d,&duplication));
        dup=duplication;
        var desc=new TextureDesc { Width=(uint)size.Width,Height=(uint)size.Height,MipLevels=1,
            ArraySize=1,Format=87,Samples=1,Usage=3,CPUAccess=0x20000 };
        Check(((delegate* unmanaged[Stdcall]<nint,TextureDesc*,nint,nint*,int>)Method(d,5))(d,&desc,0,&s));
        staging=s;
    }

    public Status Capture(Span<int> destination,uint timeoutMs=0)
    {
        ObjectDisposedException.ThrowIf(dup==0,this);
        if(destination.Length < checked(size.Width*size.Height)) throw new ArgumentException("Short frame");
        FrameInfo frame;
        nint resource=0,texture=0;
        int hr=((delegate* unmanaged[Stdcall]<nint,uint,FrameInfo*,nint*,int>)Method(dup,8))(dup,timeoutMs,&frame,&resource);
        if(hr==Timeout) return Status.Unchanged;
        Check(hr);
        try {
            if(frame.Protected!=0) return Status.Protected;
            if(frame.Presented==0) return Status.PointerOnly;
            texture=Query(resource,new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"));
            TextureDesc src;
            ((delegate* unmanaged[Stdcall]<nint,TextureDesc*,void>)Method(texture,10))(texture,&src);
            if(src.Width!=size.Width || src.Height!=size.Height || src.Format!=87 || src.Samples!=1 || src.ArraySize!=1 || src.MipLevels!=1)
                throw new NotSupportedException("Output geometry or format changed");
            ((delegate* unmanaged[Stdcall]<nint,nint,nint,void>)Method(context,47))(context,staging,texture);
            Mapped mapped;
            Check(((delegate* unmanaged[Stdcall]<nint,nint,uint,uint,uint,Mapped*,int>)Method(context,14))(context,staging,0,1,0,&mapped));
            try {
                if(mapped.RowPitch<size.Width*4) throw new InvalidDataException("Short GPU row");
                for(int y=0;y<size.Height;y++)
                    new ReadOnlySpan<int>(mapped.Address+y*mapped.RowPitch,size.Width).CopyTo(destination.Slice(y*size.Width));
            } finally { ((delegate* unmanaged[Stdcall]<nint,nint,uint,void>)Method(context,15))(context,staging,0); }
            return Status.Copied;
        } finally {
            Drop(ref texture); Drop(ref resource);
            Check(((delegate* unmanaged[Stdcall]<nint,int>)Method(dup,14))(dup));
        }
    }

    public void Dispose()
    {
        Drop(ref staging); Drop(ref dup); Drop(ref context); Drop(ref device);
    }
}
