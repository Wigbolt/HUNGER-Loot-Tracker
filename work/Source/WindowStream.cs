// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

internal sealed unsafe partial class Duplication
{
    // Windows.Graphics.Capture, free-threaded frame pool. All calls on one MTA worker.
    internal sealed class WindowStream : IDisposable
    {
        [DllImport("combase")] static extern int RoInitialize(int type);
        [DllImport("combase")] static extern void RoUninitialize();
        [DllImport("combase",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int WindowsCreateString(string text,int length,out nint value);
        [DllImport("combase")] static extern int WindowsDeleteString(nint value);
        [DllImport("combase")] static extern int RoGetActivationFactory(nint name,ref Guid iid,out nint factory);
        [DllImport("d3d11")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi,out nint result);

        static nint Factory(string type,Guid iid)
        {
            string name="Windows.Graphics.Capture."+type;
            Check(WindowsCreateString(name,name.Length,out var str));
            try { Check(RoGetActivationFactory(str,ref iid,out var factory)); return factory; }
            finally { WindowsDeleteString(str); }
        }
        static void Close(ref nint obj)
        {
            if(obj==0)return;
            Guid iid=new("30d5a829-7fa4-4026-83bb-d75bae4ea99e"); // IClosable
            if(Marshal.QueryInterface(obj,in iid,out var close)>=0) {
                ((delegate* unmanaged[Stdcall]<nint,int>)Method(close,6))(close);
                Drop(ref close);
            }
            Drop(ref obj);
        }

        nint gpu,ctx,stage,pool,session,item,winDevice;
        readonly Size size;
        bool initialized;
        public WindowStream(nint window,Size expected)
        {
            size=expected;
            Check(RoInitialize(1));
            initialized=true;
            // Release temporary COM references before Dispose uninitializes WinRT.
            try { InitializeCapture(window); }
            catch { Dispose(); throw; }
        }

        void InitializeCapture(nint window)
        {
            nint interop=0,statics=0,dxgi=0,wrapper=0;
            try {
                interop=Factory("GraphicsCaptureItem",new("3628e81b-3cac-4c60-b7f4-23ce0e0c3356"));
                Guid iid=new("79c3f95b-31f7-4ec2-a464-632ef5d30760");
                nint target=0;
                Check(((delegate* unmanaged[Stdcall]<nint,nint,Guid*,nint*,int>)Method(interop,3))(interop,window,&iid,&target));
                item=target;
                Size actual;
                Check(((delegate* unmanaged[Stdcall]<nint,Size*,int>)Method(item,7))(item,&actual));
                if(actual!=size)throw new NotSupportedException("Game window size changed");
                nint d=0,c=0,s=0,p=0,h=0;
                Check(D3D11CreateDevice(0,1,0,32,0,0,7,&d,0,&c));
                gpu=d; ctx=c;
                var desc=new TextureDesc { Width=(uint)size.Width,Height=(uint)size.Height,MipLevels=1,
                    ArraySize=1,Format=87,Samples=1,Usage=3,CPUAccess=0x20000 };
                Check(((delegate* unmanaged[Stdcall]<nint,TextureDesc*,nint,nint*,int>)Method(d,5))(d,&desc,0,&s));
                stage=s;
                dxgi=Query(d,new("54ec77fa-1377-44e6-8c32-88fd5f44c84c"));
                Check(CreateDirect3D11DeviceFromDXGIDevice(dxgi,out wrapper));
                winDevice=Query(wrapper,new("a37624ab-8d5f-4650-9d3e-9eae3d9bc670"));
                statics=Factory("Direct3D11CaptureFramePool",new("589b103f-6bbc-5df5-a991-02e28b3b66d5"));
                Check(((delegate* unmanaged[Stdcall]<nint,nint,int,int,Size,nint*,int>)Method(statics,6))(statics,winDevice,87,1,size,&p));
                pool=p;
                Check(((delegate* unmanaged[Stdcall]<nint,nint,nint*,int>)Method(p,10))(p,item,&h));
                session=h;
                Guid rate=new("67c0ea62-1f85-5061-925a-239be0ac09cb"); // IGraphicsCaptureSession5
                if(Marshal.QueryInterface(h,in rate,out var pacing)>=0) {
                    ((delegate* unmanaged[Stdcall]<nint,long,int>)Method(pacing,7))(pacing,TimeSpan.FromMilliseconds(350).Ticks);
                    Drop(ref pacing);
                }
                Check(((delegate* unmanaged[Stdcall]<nint,int>)Method(h,6))(h));
            }
            finally { Drop(ref statics); Drop(ref wrapper); Drop(ref dxgi); Drop(ref interop); }
        }

        public void Read(Action<Bitmap> inspect,Rectangle[] regions=null)
        {
            nint frame=0,surface=0,access=0,tex=0;
            Check(((delegate* unmanaged[Stdcall]<nint,nint*,int>)Method(pool,7))(pool,&frame));
            if(frame==0)return;
            try {
                Size actual;
                Check(((delegate* unmanaged[Stdcall]<nint,Size*,int>)Method(frame,8))(frame,&actual));
                if(actual!=size)return;
                Check(((delegate* unmanaged[Stdcall]<nint,nint*,int>)Method(frame,6))(frame,&surface));
                access=Query(surface,new("a9b3d012-3df2-4ee3-b8d1-8695f457d3c1"));
                Guid iid=new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
                Check(((delegate* unmanaged[Stdcall]<nint,Guid*,nint*,int>)Method(access,3))(access,&iid,&tex));
                CopyRegions(ctx,stage,tex,size,regions);
                Mapped data;
                Check(((delegate* unmanaged[Stdcall]<nint,nint,uint,uint,uint,Mapped*,int>)Method(ctx,14))(ctx,stage,0,1,0,&data));
                try {
                    using var view=new Bitmap(size.Width,size.Height,(int)data.RowPitch,PixelFormat.Format32bppRgb,(nint)data.Address);
                    inspect(view);
                } finally { ((delegate* unmanaged[Stdcall]<nint,nint,uint,void>)Method(ctx,15))(ctx,stage,0); }
            } finally { Drop(ref tex); Drop(ref access); Drop(ref surface); Close(ref frame); }
        }
        public void Dispose()
        {
            Close(ref session); Close(ref pool); Drop(ref item); Close(ref winDevice);
            Drop(ref stage); Drop(ref ctx); Drop(ref gpu);
            if(initialized) { initialized=false; RoUninitialize(); }
        }
    }
}
