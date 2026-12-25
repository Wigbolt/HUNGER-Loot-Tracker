// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copied into temporary source trees only. No desktop reads, launcher or live inputs.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

class LocalPerf {
    [STAThread]
    static void Main(){
        FixtureInput.GuardBenchmark();
        Loot.RunLocalPerf();
    }
}

partial class Loot {
    static Loot(){positionFile=Path.Combine(AppContext.BaseDirectory,"position.txt");}

    static void Sample(string name, Action work){
        for(int i=-20;i<200;i++){
            long allocated=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            work();
            double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
            if(i>=0)Console.WriteLine(FormattableString.Invariant($"{name},{i},{ms:F6},{bytes}"));
        }
    }

    public static void RunLocalPerf(){
        Init();
        using var frame=CreateCapture();
        using var reader=new BinaryReader(Resource("finds"));
        string[] names={"Bronze Key","Silver Key","Gold Key","Ebony","Polished Handle","Basic Ampoule",
                        "Cloth Armour Plate","Ceramic Armour Plate","Raw Peppercorn","Rusty Tongs"};
        using(var g=Graphics.FromImage(frame)){
            g.Clear(Color.FromArgb(30,30,30));
            for(int i=0;i<names.Length;i++){
                reader.BaseStream.Position=findOffsets.Value[names[i]];
                using var bytes=new MemoryStream(reader.ReadBytes(reader.ReadInt32()));
                using var icon=new Bitmap(bytes);
                g.DrawImage(icon,112*i,0,106,106);
            }
        }
        CachePixels(frame);
        Console.WriteLine("Metric,Index,Ms,Bytes");
        Sample("Recognize10",()=>{
            for(int i=0;i<names.Length;i++){
                int x=112*i;
                var p=Identify(frame,x,0,IconFeatures(frame,x,0,false),container:true);
                if(p?.name!=names[i])throw new Exception($"Expected {names[i]}, read {p?.name}");
            }
        });
        Bitmap snapshot=null;
        try{
            Sample("InventoryCopy",()=>CopySnapshot(frame,ref snapshot));
            if(snapshot.GetPixel(32,32)!=frame.GetPixel(32,32))throw new Exception("Snapshot mismatch");
        }finally{snapshot?.Dispose();}
        using var layer=new PriceLayer();
        layer.MeasureDrawing();
    }

    partial class PriceLayer {
        public void MeasureDrawing(){
            scale=1;
            gridOffset=Point.Empty;
            SetCanvas(new Rectangle(0,0,1006,1440));
            labels=new();
            var product=new Product{name="Fresh Gunpowder",price=2,max=99};
            for(int i=0;i<6;i++)labels.Add(new TagPrice{x=115+112*i,y=533,width=106,product=product,qty=12});
            var bounds=Viewport(0);
            inset=bounds.Top;
            using var tile=new Bitmap(bounds.Width,bounds.Height);
            using var g=Graphics.FromImage(tile);
            using var args=new PaintEventArgs(g,new Rectangle(Point.Empty,tile.Size));
            Sample("PricePaint6",()=>{
                g.ResetTransform();
                g.Clear(Color.Transparent);
                DrawLayer(args);
                g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            });
            foreach(var tag in labels)
                if(tile.GetPixel(tag.x+14,660-inset).A==0)throw new Exception("Missing price bar");
        }
    }
}
