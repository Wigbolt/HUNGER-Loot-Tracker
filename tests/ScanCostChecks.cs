// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

partial class Loot {
    // Same inputs and build harness on both versions. No game capture or profile access.
    public static int ScanCost(){
        FixtureInput.GuardBenchmark();
        Init(); LoadDigits();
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
        using var data=new MemoryStream();
        using var log=new BinaryWriter(data);
        var random=new Random(187);
        // Pixel-perfect reference for both icon widths and all 400 outputs.
        for(int i=0;i<50;i++){
            int x=random.Next(900);
            foreach(bool wide in new[]{false,true})
                foreach(float f in IconFeatures(frame,x,0,wide))log.Write(f);
        }
        for(int i=0;i<50;i++){
            void Paint(int digit,int right){
                var points=glyphs[digit];
                int dx=right-points.Max(p=>p.X);
                foreach(var p in points)frame.SetPixel(dx+p.X,202+p.Y,Color.White);
            }
            int n=i+1,left=i%50*50;
            Paint(n%10,left+25);
            if(n>=10)Paint(n/10,left+12);
        }
        Console.WriteLine("metric,iteration,ms,bytes");
        void Measure(string name,Action work){
            for(int i=-40;i<240;i++){
                long startBytes=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                work();
                double elapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-startBytes;
                if(i>=0)Console.WriteLine(FormattableString.Invariant($"{name},{i},{elapsed:F6},{bytes}"));
            }
        }
        Measure("icons10",()=>{
            for(int i=0;i<names.Length;i++){
                var item=Match(frame,i*112,0,container:true);
                if(item?.name!=names[i])throw new Exception("Icon "+i);
            }
        });
        foreach(bool scaled in new[]{false,true}){
            frame.Tag=scaled?new Size(2304,1440):null;
            for(int i=0;i<50;i++)log.Write(Amount(frame,i*50,200,false));
            Measure(scaled?"scaled50":"native50",()=>{
                for(int i=0;i<50;i++)if(Amount(frame,i*50,200,false)!=i+1)throw new Exception("Count "+(i+1));
            });
        }
        foreach(bool scaled in new[]{false,true}){
            frame.Tag=scaled?new Size(2304,1440):null;
            for(int i=0;i<800;i++){
                int x=(i%50)*50;
                for(int j=0;j<12;j++)frame.SetPixel(x+random.Next(26),200+random.Next(23),Color.FromArgb(random.Next(0x1000000)|unchecked((int)0xff000000)));
                log.Write(Amount(frame,x,200,false));
                log.Write(Amount(frame,x,200,true));
            }
        }
        // Check the entire ordered ranking, including losing and tied variants.
        // Do this outside the timings so a large fingerprint cannot skew them.
        for(int i=0;i<100;i++){
            var pixels=new byte[400];
            random.NextBytes(pixels);
            var scores=Batch.Evaluate(Features(pixels));
            for(int j=0;j<iconProducts.Length*3;j++)log.Write(scores[j]);
        }
        Console.Error.WriteLine(Convert.ToHexString(SHA256.HashData(data.ToArray())));
        return 0;
    }
}
