// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class UiFont
{
    public enum Weight { Regular, Semibold, Bold }

    public const string FamilyName="Buddy Sans";
    const string SemiboldName="Buddy Sans Semibold";
    static readonly Lazy<PrivateFaces> faces=new(Load);

    // GDI+ can use the bytes until the last font is released. Keep them pinned for the process lifetime.
    sealed record PrivateFaces(PrivateFontCollection Collection,byte[][] Buffers,FontFamily Regular,FontFamily Semibold);

    public static Font Pixels(float size,Weight weight=Weight.Regular)=>Create(size,weight,GraphicsUnit.Pixel);
    public static Font Points(float size,Weight weight=Weight.Regular)=>Create(size,weight,GraphicsUnit.Point);
    public static void SetApplicationDefault()
    {
        // Keep the 9 pt WinForms default size and let WinForms apply the system text scale.
        if(faces.Value!=null)Application.SetDefaultFont(Points(9));
    }

    static Font Create(float size,Weight weight,GraphicsUnit unit)
    {
        var fonts=faces.Value;
        var style=weight==Weight.Bold?FontStyle.Bold:FontStyle.Regular;
        if(fonts!=null)
            return new Font(weight==Weight.Semibold?fonts.Semibold:fonts.Regular,size,style,unit);
        return new Font(weight==Weight.Semibold?"Segoe UI Semibold":"Segoe UI",size,style,unit);
    }

    static unsafe PrivateFaces Load()
    {
        using var resource=typeof(UiFont).Assembly.GetManifestResourceStream("buddy-sans.br");
        if(resource==null)return null;
        var collection=new PrivateFontCollection();
        var registrations=new IntPtr[3];
        bool loaded=false;
        try {
            using var unpack=new BrotliStream(resource,CompressionMode.Decompress);
            using var reader=new BinaryReader(unpack);
            var lengths=new[]{reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32()};
            var buffers=new byte[lengths.Length][];
            for(int i=0;i<buffers.Length;i++){
                int length=lengths[i];
                if(length<=0 || length>512*1024)return null;
                var bytes=GC.AllocateUninitializedArray<byte>(length,pinned:true);
                unpack.ReadExactly(bytes);
                buffers[i]=bytes;
                fixed(byte* data=bytes){
                    // WinForms controls and TextRenderer select by name in GDI.
                    registrations[i]=AddFontMemResourceEx((IntPtr)data,(uint)length,IntPtr.Zero,out _);
                    if(registrations[i]==IntPtr.Zero)return null;
                    collection.AddMemoryFont((IntPtr)data,length);
                }
            }
            FontFamily regular=null,semibold=null;
            foreach(var family in collection.Families){
                if(family.Name==FamilyName)regular=family;
                else if(family.Name==SemiboldName)semibold=family;
                else family.Dispose();
            }
            if(regular==null || semibold==null || !regular.IsStyleAvailable(FontStyle.Bold)){
                regular?.Dispose();
                semibold?.Dispose();
                return null;
            }
            loaded=true;
            return new PrivateFaces(collection,buffers,regular,semibold);
        } catch(Exception ex) when(ex is IOException or InvalidDataException or ArgumentException or ExternalException){
            return null;
        } finally {
            if(!loaded){
                collection.Dispose();
                foreach(var registration in registrations)
                    if(registration!=IntPtr.Zero)RemoveFontMemResourceEx(registration);
            }
        }
    }

    [DllImport("gdi32.dll",ExactSpelling=true)]
    static extern IntPtr AddFontMemResourceEx(IntPtr data,uint size,IntPtr reserved,out uint count);

    [DllImport("gdi32.dll",ExactSpelling=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool RemoveFontMemResourceEx(IntPtr handle);
}
