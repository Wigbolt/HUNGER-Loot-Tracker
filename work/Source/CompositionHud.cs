// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// UI-thread only. The D3D device here never owns the desktop duplication context.
// ABI slots are from dcomp.h (IDCompositionDesktopDevice) and d2d1.h (ID2D1RenderTarget).
internal sealed unsafe class CompositionHud : IDisposable
{
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint adapter,uint type,nint software,
        uint flags,nint levels,uint count,uint sdk,nint* device,nint featureLevel,nint* context);
    [DllImport("d2d1.dll")] static extern int D2D1CreateDevice(nint dxgi,nint properties,nint* device);
    [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice2(nint renderingDevice,Guid* iid,nint* result);
    [StructLayout(LayoutKind.Sequential)] struct BitmapProps {
        public uint Format,Alpha;
        public float DpiX,DpiY;
    }
    [StructLayout(LayoutKind.Sequential)] struct Rect {
        public float Left,Top,Right,Bottom;
    }
    static nint Method(nint obj,int slot)=>(*(nint**)obj)[slot];
    static void Check(int hr){ if(hr<0)Marshal.ThrowExceptionForHR(hr); }
    static void Drop(ref nint p){ if(p!=0){Marshal.Release(p);p=0;} }
    static int Call(nint obj,int slot)=>((delegate* unmanaged[Stdcall]<nint,int>)Method(obj,slot))(obj);
    static void Set(nint obj,int slot,nint value)=>
        Check(((delegate* unmanaged[Stdcall]<nint,nint,int>)Method(obj,slot))(obj,value));

    nint device,target,visual,surface,context;
    Point offset;
    readonly Size size;
    public Size Size=>size;
    public double UploadMs {get;private set;}
    public double CommitMs {get;private set;}
    public int Commits {get;private set;}
    public int Uploads {get;private set;}

    public string Adapter {get;}
    // Share prepared D3D and D2D devices only on the same UI thread and GPU.
    // Targets, visuals, surfaces and composition commits remain window-owned.
    [ThreadStatic] static nint slideDevice,slideD2D;
    [ThreadStatic] static string slideAdapter;
    internal static bool SlideDeviceReady=>slideDevice!=0 && Call(slideDevice,39)>=0;
    internal static void ResetSlideDevice(){
        Drop(ref slideD2D);
        Drop(ref slideDevice);
        slideAdapter=null;
    }
    public CompositionHud(nint hwnd,Size size,bool slide=false){
        this.size=size;
        nint d3d=0,dxgi=0,d2d=0,d=0,t=0,v=0,s=0;
        try {
            if(SlideDeviceReady && (slide ||
                Duplication.WithPrimary(Size.Empty,static (_,_)=>{})==slideAdapter)){
                Adapter=slideAdapter;
                d3d=slideDevice;
                Marshal.AddRef(d3d);
            }else{
                Adapter=Duplication.WithPrimary(Size.Empty,(adapter,output)=>{
                    nint created=0;
                    Check(D3D11CreateDevice(adapter,0,0,0x20,0,0,7,&created,0,null));
                    d3d=created;
                });
                if(slide){
                    ResetSlideDevice();
                    Marshal.AddRef(d3d);
                    slideDevice=d3d;
                    slideAdapter=Adapter;
                }
            }
            Guid iid=new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Check(Marshal.QueryInterface(d3d,in iid,out dxgi));
            if(slideD2D!=0 && d3d==slideDevice){
                d2d=slideD2D;
                Marshal.AddRef(d2d);
            }else{
                Check(D2D1CreateDevice(dxgi,0,&d2d));
                if(slide){
                    Marshal.AddRef(d2d);
                    slideD2D=d2d;
                }
            }
            iid=new Guid("5f4633fe-1e08-4cb8-8c75-ce24333f5602");
            Check(DCompositionCreateDevice2(d2d,&iid,&d));
            device=d;
            Check(((delegate* unmanaged[Stdcall]<nint,nint,int,nint*,int>)Method(d,24))(d,hwnd,1,&t));
            target=t;
            Check(((delegate* unmanaged[Stdcall]<nint,nint*,int>)Method(d,6))(d,&v));
            visual=v;
            // B8G8R8A8_UNORM, premultiplied alpha.
            Check(((delegate* unmanaged[Stdcall]<nint,uint,uint,uint,uint,nint*,int>)Method(d,8))
                (d,(uint)size.Width,(uint)size.Height,87,1,&s));
            surface=s;
            Set(visual,15,surface);
            Set(target,3,visual);
        } catch {Dispose();throw;}
        finally {Drop(ref d2d);Drop(ref dxgi);Drop(ref d3d);}
    }

    // IDCompositionDevice2::CreateAnimation and IDCompositionVisual::SetOffsetY(animation).
    // One segment, initial velocity 2 * distance / duration, zero velocity at rest.
    public void Slide(float from,float to,double seconds){
        nint animation=0;
        try{
            Check(((delegate* unmanaged[Stdcall]<nint,nint*,int>)Method(device,23))(device,&animation));
            float rate=(to-from)/(float)seconds;
            Check(((delegate* unmanaged[Stdcall]<nint,double,float,float,float,float,int>)Method(animation,5))
                (animation,0,from,2*rate,-rate/(float)seconds,0));
            Check(((delegate* unmanaged[Stdcall]<nint,double,float,int>)Method(animation,8))(animation,seconds,to));
            Set(visual,5,animation);
        }finally{Drop(ref animation);}
    }

    // Only the surface owns BeginDraw/EndDraw. Its D2D context is borrowed for this update.
    public void Present(Action<CompositionHud> paint){
        Guid iid=new("e8f7fe7a-191c-466d-ad95-975678bda998");
        nint dc=0;
        Point origin;
        Check(((delegate* unmanaged[Stdcall]<nint,nint,Guid*,nint*,Point*,int>)Method(surface,3))
            (surface,0,&iid,&dc,&origin));
        context=dc;
        offset=origin;
        int hr;
        try {
            ((delegate* unmanaged[Stdcall]<nint,float,float,void>)Method(dc,51))(dc,96,96);
            ((delegate* unmanaged[Stdcall]<nint,nint,void>)Method(dc,47))(dc,0);
            UploadMs=0;
            paint(this);
        } finally {
            Drop(ref context);
            hr=Call(surface,4);
        }
        Check(hr);
        long tick=System.Diagnostics.Stopwatch.GetTimestamp();
        using(new Loot.Measure(Loot.Stage.Commit))Check(Call(device,3));
        CommitMs=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;
        Commits++;
    }

    [StructLayout(LayoutKind.Sequential)] struct Ellipse {public float X,Y,Rx,Ry;}
    public void Dot(int x,int y,int radius,Color color,float opacity){
        float* rgba=stackalloc float[]{color.R/255f,color.G/255f,color.B/255f,opacity};
        nint brush=0;
        var ellipse=new Ellipse{X=offset.X+x,Y=offset.Y+y,Rx=radius,Ry=radius};
        Check(((delegate* unmanaged[Stdcall]<nint,float*,nint,nint*,int>)Method(context,8))(context,rgba,0,&brush));
        try {((delegate* unmanaged[Stdcall]<nint,Ellipse*,nint,void>)Method(context,21))(context,&ellipse,brush);}
        finally {Drop(ref brush);}
    }

    // Retain only the current frame and two lines used during a transition.
    // Font and coin rasterization stays identical to the launcher's private font assets.
    readonly nint[] layers=new nint[3];
    readonly string[] keys=new string[3];
    Bitmap scratch;
    public void Layer(int index,string key,Action<Graphics> raster,float opacity,int dy=0,int clipHeight=0){
        if(opacity<=0)return;
        if(layers[index]==0 || keys[index]!=key){
            var bitmap=scratch??=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(bitmap)){
                g.Clear(Color.Transparent);
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                raster(g);
            }
            long upload=System.Diagnostics.Stopwatch.GetTimestamp();
            var bits=bitmap.LockBits(new Rectangle(Point.Empty,size),ImageLockMode.ReadOnly,bitmap.PixelFormat);
            nint layer=layers[index];
            try {
                // ID2D1Bitmap::CopyFromMemory, same size and premultiplied BGRA format.
                // Keep the create path for unsupported updates and device errors.
                if(layer==0 || ((delegate* unmanaged[Stdcall]<nint,nint,nint,uint,int>)Method(layer,10))
                    (layer,0,bits.Scan0,(uint)bits.Stride)<0){
                    layer=0;
                    var props=new BitmapProps{Format=87,Alpha=1,DpiX=96,DpiY=96};
                    Check(((delegate* unmanaged[Stdcall]<nint,Size,nint,uint,BitmapProps*,nint*,int>)Method(context,4))
                        (context,size,bits.Scan0,(uint)bits.Stride,&props,&layer));
                    Drop(ref layers[index]);
                    layers[index]=layer;
                }
            } finally {bitmap.UnlockBits(bits);}
            keys[index]=key;
            UploadMs+=System.Diagnostics.Stopwatch.GetElapsedTime(upload).TotalMilliseconds;
            Uploads++;
        }
        int top=clipHeight==0?0:(size.Height-clipHeight)/2;
        int bottom=clipHeight==0?size.Height:top+clipHeight;
        top=Math.Max(top,dy);
        bottom=Math.Min(bottom,size.Height+dy);
        if(top>=bottom)return;
        var src=new Rect{Top=top-dy,Bottom=bottom-dy,Right=size.Width};
        var dest=new Rect{Left=offset.X,Top=offset.Y+top,Right=offset.X+size.Width,Bottom=offset.Y+bottom};
        ((delegate* unmanaged[Stdcall]<nint,nint,Rect*,float,uint,Rect*,void>)Method(context,26))
            (context,layers[index],&dest,opacity,0,&src);
    }
    public void Dispose(){
        scratch?.Dispose();
        scratch=null;
        for(int i=0;i<layers.Length;i++)Drop(ref layers[i]);
        Drop(ref surface);Drop(ref visual);Drop(ref target);Drop(ref device);
    }
}
