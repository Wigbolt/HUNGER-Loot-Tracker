// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Test-only entry point. Every input is a full recorded frame, never a desktop capture.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;

partial class Loot {
    public static class TraderFormats {
        static void Render(Graphics g,Bitmap source,Size size,bool native){
            if(native){
                if(source.Size!=size)throw new InvalidDataException("Incorrect native dimensions");
                g.DrawImageUnscaled(source,0,0);
                return;
            }
            if(source.Size!=new Size(2560,1440))throw new InvalidDataException("Expected 1440p source");
            // Keep the 16:9 coordinate system top-aligned on tall displays.
            g.Clear(Color.Black);
            if(size.Width*9<=size.Height*16){
                g.DrawImage(source,new Rectangle(0,0,size.Width,(int)Math.Round(size.Width*9d/16)));
                return;
            }
            // Use the physical pane separation of the 2560x720 recording.
            double z=size.Height/1440d;
            int cut=(int)Math.Round(1240*z),shift=(int)Math.Round(1212*z);
            using var tile=new Bitmap((int)Math.Round(2560*z),size.Height);
            using(var t=Graphics.FromImage(tile))t.DrawImage(source,new Rectangle(Point.Empty,tile.Size));
            g.DrawImageUnscaledAndClipped(tile,new Rectangle(0,0,cut,size.Height));
            g.DrawImage(tile,new Rectangle(cut+shift,0,tile.Width-cut,size.Height),
                new Rectangle(cut,0,tile.Width-cut,size.Height),GraphicsUnit.Pixel);
        }

        static Dictionary<string,string> Read(Loot app,string file,Size size,bool native,out double scanMs){
            using var original=new Bitmap(file);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            app.preparedDisplay=size;
            using var screen=new WideFrame(size,CaptureMode.Hub);
            screen.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            using(var g=Graphics.FromImage(screen.Image))Render(g,original,size,native);
            app.wideFrame=screen;
            TraderView view;
            long start=Stopwatch.GetTimestamp();
            try{
                int origin=app.TraderAt(0)?0:viewLeft>0 && app.TraderAt(viewLeft)?viewLeft:-1;
                view=origin<0?null:app.CaptureAlignedTrader(ref origin,true,Point.Empty);
            }finally{
                scanMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                app.wideFrame=null;
            }
            var values=new Dictionary<string,string>();
            void Put(string field,object value){
                if(value!=null)values.Add(field,value.ToString());
            }
            if(view==null)return values;
            Put("Vendor",view.Shop.Vendor);
            Put("Rank",view.Shop.Rank);
            Put("Timer",view.Shop.Remaining?.Ticks/TimeSpan.TicksPerSecond);
            foreach(var row in view.Rows){
                Put("Ask/"+row.Position,row.Copper);
                Put("Name/"+row.Position,row.Name);
                Put("Badge/"+row.Position,row.Quantity);
            }
            foreach(var bid in view.Bids??[]){
                string slot=bid.Section+"/"+bid.Slot;
                Put("Bid/"+slot,bid.Copper);
                Put("Item/"+slot,bid.Name);
                Put("Count/"+slot,bid.Badge);
            }
            return values;
        }

        [STAThread] public static void Main(string[] args){
            using var process=Process.GetCurrentProcess();
            var cpu=process.TotalProcessorTime;
            var elapsed=Stopwatch.StartNew();
            Init();LoadDigits();
            using var app=new Loot();
            var results=new Dictionary<string,Dictionary<string,string>>();
            var times=new Dictionary<string,double>();
            foreach(string line in File.ReadLines(args[0])){
                var pair=line.Split('\t');
                var parts=pair[0].Split('/');
                var wh=parts[1].Split('x');
                var size=new Size(int.Parse(wh[0]),int.Parse(wh[1]));
                results.Add(pair[0],Read(app,pair[1],size,parts[0]=="native",out var ms));
                times.Add(pair[0],ms);
            }
            elapsed.Stop();
            if(args.Length==3){
                process.Refresh();
                File.WriteAllText(args[2],JsonSerializer.Serialize(new {
                    ScanMs=times,ElapsedMs=elapsed.Elapsed.TotalMilliseconds,
                    CpuMs=(process.TotalProcessorTime-cpu).TotalMilliseconds,
                    PeakWorkingSet=process.PeakWorkingSet64,EndPrivate=process.PrivateMemorySize64
                }));
            }
            File.WriteAllText(args[1],JsonSerializer.Serialize(results));
        }
    }
}
