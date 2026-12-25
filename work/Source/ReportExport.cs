// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;

partial class Loot {
    // UI-owned journal and sprites must never be touched by the encoder.
    [ThreadStatic] static Bitmap[] exportCoins;
    [ThreadStatic] static FontFamily exportFace;
    Task pngWriter=Task.CompletedTask;
    void FlushPng()=>pngWriter.GetAwaiter().GetResult();

    static Expedition SnapshotReport(Expedition r){
        var copy=new Expedition{id=r.id,result=r.result,value=r.value,pouch=r.pouch,
            seconds=r.seconds,minutes=r.minutes,partial=r.partial,note=r.note,
            map=r.map,party=r.party,cause=r.cause,protectedLoot=r.protectedLoot,cachedSplit=r.cachedSplit};
        foreach(var f in r.finds)copy.finds.Add(new FindValue{name=f.name,quantity=f.quantity,value=f.value});
        return copy;
    }

    void QueuePng(string file,Expedition current,List<Expedition> history){
        var log=logFile;
        string id=current.id;
        void Failure(Exception error){
            string message="REPORT PNG ERROR "+id+" "+error.Message;
            if(log!=null){
                var line=DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+"  "+message+Environment.NewLine;
                hubPerf.Enqueue(()=>File.AppendAllText(log,line));
            }
            try{
                if(IsHandleCreated)BeginInvoke(new Action(()=>{
                    if(lastReport==file)status.Text="History saved. PNG export failed.";
                }));
            }catch(InvalidOperationException){}
        }
        var run=SnapshotReport(current);
        var prior=history.ConvertAll(SnapshotReport);
        var icons=new Bitmap[3];
        FontFamily face=null;
        try{
            for(int i=0;i<icons.Length;i++)icons[i]=(Bitmap)CoinSprite(i,64).Clone();
            if(frizFace!=null){
                using var font=GameFace(16);
                face=font.FontFamily;
            }
        }catch(Exception error){
            foreach(var icon in icons)icon?.Dispose();
            Failure(error);
            return;
        }
        // Serialize the initial card, late game time and cause/party updates.
        // Never block a scan waiting for the preceding version.
        pngWriter=pngWriter.ContinueWith(_=>{
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                exportCoins=icons;
                exportFace=face;
                using var card=RunCard(run,prior);
                card.Save(temp,System.Drawing.Imaging.ImageFormat.Png);
                File.Move(temp,file,true);
            }catch(Exception error){
                Failure(error);
            }finally{
                exportCoins=null;
                exportFace=null;
                face?.Dispose();
                foreach(var icon in icons)icon.Dispose();
                try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        },TaskScheduler.Default);
    }
}
