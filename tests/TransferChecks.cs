// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Loot {
    static void ClipTiles(string path,int w,int h,Action<Bitmap,int> check){
        using var file=File.OpenRead(path);
        var bytes=GC.AllocateArray<byte>(w*h*4,pinned:true);
        unsafe{fixed(byte* p=bytes){
            using var tile=new Bitmap(w,h,4*w,PixelFormat.Format32bppArgb,(IntPtr)p);
            for(int i=0;file.Position<file.Length;i++){ file.ReadExactly(bytes); check(tile,i); }
        }}
    }
    static void CheckTransferClips(){
        string folder=Environment.GetEnvironmentVariable("TRANSFER_CLIPS");
        using(var app=new Loot()){
            var plate=TestItem("Cloth Armour Plate",3,3);
            var prior=new Reading{full=true,lockboxVisible=true,equipped={plate}};
            var empty=new Reading{full=true,lockboxVisible=true};
            if(!app.RetryTransfer(prior,empty) || app.RetryTransfer(prior,empty))throw new Exception("Removal retry");
            app.CheckReading("empty before plates",true,0,0,new Entry[0]);
            app.CheckReading("belt",true,0,165,new Entry[0],plate);
            app.CheckReading("box",true,0,165,new[]{TestItem("Cloth Armour Plate",100,3)});
            app.CheckReading("box cached",false,0,165,new Entry[0]);
            app.CheckReading("removed",true,0,0,new Entry[0]);
        }
        if(folder==null)return;
        using(var app=new Loot())
        using(var frame=CreateCapture())
        using(var scanner=new Scanner())
        using(var stream=File.OpenRead(Path.Combine(folder,"full.raw"))){
            app.showGain.Checked=false;
            app.ResetRun();
            app.CheckReading("start",true,0,0,new Entry[0],TestItem("Silver Pocket",9,1));
            int seen=0,mismatches=0;
            long previousValue=-1;
            for(int i=0;i<160;i++){
                stream.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan()));
                CachePixels(frame);
                if(Header(frame,88,168)){
                    var panel=scanner.Read(frame,true,0).GetAwaiter().GetResult();
                    app.Live(frame,panel);
                    if(app.loot!=previousValue){
                        Console.WriteLine($"Plate test frame {i} loot={app.loot} {app.hoverGrid}");
                        previousValue=app.loot;
                    }
                    if(i>=2){seen++;if(app.loot!=247)mismatches++;}
                }
                cachedFrame=null;
            }
            Console.WriteLine($"Plate test full {seen}, mismatches={mismatches}");
            if(seen<140 || mismatches!=0)throw new Exception("Unstable transfer");
            using var finish=File.OpenRead(Path.Combine(folder,"end.raw"));
            int finalFrames=0;
            for(int i=0;i<48;i++){
                finish.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan()));
                CachePixels(frame);
                if(Header(frame,88,168)){
                    app.Live(frame,scanner.Read(frame,true,0).GetAwaiter().GetResult());
                    finalFrames++;
                    if(finalFrames>3 && app.loot!=2215)throw new Exception($"Final frame {i} loot={app.loot}");
                }
                cachedFrame=null;
            }
            if(finalFrames<10)throw new Exception("Missing final panels");
            Console.WriteLine($"PASS final loot {app.loot} across {finalFrames} panels");

        }

        int times=0;
        ClipTiles(Path.Combine(folder,"time.raw"),104,40,(tile,i)=>{
            int time=ReadMinutes(tile,false);
            if(time==2)times++;
            else if(time>=0 || i>=14)throw new Exception($"clock mismatch at {i} {time}");
        });
        int xp=0;
        ClipTiles(Path.Combine(folder,"death.raw"),504,84,(tile,i)=>{
            if(FailedBanner(tile)){
                if(i<63)throw new Exception("Report over death cause");
                xp++;
            }
        });
        if(times<50 || xp<8)throw new Exception("Missing footer");
        Console.WriteLine($"PASS clock {times}, death XP {xp}");
    }
}
