// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Loot {
    static void CheckBridge(){
        var now=DateTime.UtcNow;
        var cycle=new RaidCycle();
        if(cycle.Observe(EntrySignal.Loading,true,now,Bridge) ||
           cycle.Observe(EntrySignal.Loading,true,now.AddMilliseconds(200),Bridge) ||
           cycle.Status!="Loading Jacques Bridge" ||
           cycle.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(500),Farm) ||
           cycle.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(700),Bridge) ||
           !cycle.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(900),Bridge))
            throw new Exception("Mixed spawn signals");
        var path=Environment.GetEnvironmentVariable("BRIDGE_RAW");
        if(string.IsNullOrEmpty(path))return;
        var raw=File.ReadAllBytes(path);
        const int stride=728*156;
        int n=raw.Length/stride;
        var load=new string[n];
        var spawn=new string[n];
        var pixels=new int[stride];
        var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
        try {
            using var a=new Bitmap(464,88,728*4,PixelFormat.Format32bppArgb,pin.AddrOfPinnedObject());
            using var b=new Bitmap(728,68,728*4,PixelFormat.Format32bppArgb,pin.AddrOfPinnedObject()+88*728*4);
            for(int i=0;i<n;i++){
                for(int j=0;j<stride;j++)pixels[j]=unchecked((int)0xff000000)|(raw[i*stride+j]<<8);
                load[i]=LoadingMap(a);spawn[i]=SpawnMap(b);
                if(load[i]!=null && (i<85 || i>130 || load[i]!=Bridge) ||
                   spawn[i]!=null && (i<160 || i>204 || spawn[i]!=Bridge))throw new Exception("Unexpected map at "+i);
            }
        }finally{pin.Free();}
        Console.WriteLine($"Jacques Bridge {n} frames, load {Array.IndexOf(load,Bridge)}..{Array.LastIndexOf(load,Bridge)} spawn {Array.IndexOf(spawn,Bridge)}..{Array.LastIndexOf(spawn,Bridge)}");
        for(int offset=0;offset<1200;offset+=25){
            cycle=new RaidCycle();
            bool loaded=false,started=false;
            for(int ms=offset;ms<n*100;){
                var clock=now.AddMilliseconds(ms);
                var signal=cycle.Next(clock);
                string map=signal==EntrySignal.Loading?load[ms/100]:signal==EntrySignal.Spawn?spawn[ms/100]:null;
                if(cycle.Observe(signal,map!=null,clock,map)){started=true;break;}
                loaded|=cycle.Status=="Loading Jacques Bridge";
                ms+=map!=null?145:290;
            }
            if(!loaded || !started)throw new Exception("Missed phase "+offset);
        }
        Console.WriteLine("PASS 48 replay offsets");
    }
}
