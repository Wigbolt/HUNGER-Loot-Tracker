// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Globalization;
class BagVideo
{
    [STAThread] static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Loot.ReplayInventory(args);
    }
}
partial class Loot
{
    public static void ReplayInventory(string[] args)
    {
        Init();
        using var app=new Loot();
        using var layer=new InventoryLayer();
        using var frame=CreateCapture();
        using var canvas=new Bitmap(2560,1440,PixelFormat.Format32bppArgb);
        var bytes=MemoryMarshal.AsBytes(boundPixels.AsSpan());
        string dir=args[0];
        Directory.CreateDirectory(dir);
        using var log=new StreamWriter(Path.Combine(dir,"items.tsv"));
        var info=new ProcessStartInfo(args[1]){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true};
        foreach(string arg in new[]{"-nostdin","-loglevel","error","-ss",args[3],"-i",args[2],"-t",args[4],"-an",
            "-vf","fps=15,scale=2560:1440:in_color_matrix=bt709","-pix_fmt","bgra","-f","rawvideo","pipe:1"})
            info.ArgumentList.Add(arg);
        using var decoder=Process.Start(info);
        using var input=decoder.StandardOutput.BaseStream;
        int n=0;
        string previousKey=null,lastFile=null;
        while(true) {
            var got=input.Read(bytes);
            if(got==0)break;
            input.ReadExactly(bytes.Slice(got));
            CachePixels(frame);
            bool full=Header(frame,88,168),loot=!full && Header(frame,1098,674);
            bool pouch=!full && !loot && PouchAnchor(frame,1314,139);
            string key="-";
            if(full || loot || pouch) {
                if(pouch)data=new Reading();
                else Scan(frame,full?12:10);
                var items=data.slots.Where(e=>e.slot<=data.capacity).ToArray();
                var names=string.Join("|",items.Select(e=>$"{e.slot} {e.item?.name??"?"} x{e.count}"));
                app.prices.shown=!full ? Inspect(frame,app.prices.shown) : new();
                var tags=string.Join("|",app.prices.shown.Select(t=>t.id));
                key=$"{full} {data.capacity} {data.valid} {names} {tags}";
                log.WriteLine($"{n}\t{double.Parse(args[3])+n/15d:F3}\t{(full?"tab":"loot")}\t{items.Length}\t{items.Count(e=>e.item!=null && e.count>0 && e.item.UnitPrice>0)}\t{app.prices.shown.Count}\t{names}\t{tags}");
                if(key!=previousKey) {
                    using var g=Graphics.FromImage(canvas);
                    g.Clear(Color.Transparent);
                    if(!full)app.prices.PaintPrices(g);
                    if(data.valid) {
                        layer.Present(frame,data,Point.Empty,1,1,Point.Empty,false,Rectangle.Empty,true);
                        g.TranslateTransform(layer.Left,layer.Top);
                        layer.PaintLabels(g);
                    }
                }
            } else if(key!=previousKey) {
                app.prices.shown.Clear();
                using var g=Graphics.FromImage(canvas);
                g.Clear(Color.Transparent);
            }
            string path=Path.Combine(dir,$"{n:0000}.png");
            if(key==previousKey)File.Copy(lastFile,path,true);
            else {canvas.Save(path,ImageFormat.Png);lastFile=path;}
            previousKey=key;
            n++;
        }
        decoder.WaitForExit();
        if(decoder.ExitCode!=0 || n==0)throw new IOException("Replay decode failed");
        Console.WriteLine($"{dir}: {n} frames");
    }
}
