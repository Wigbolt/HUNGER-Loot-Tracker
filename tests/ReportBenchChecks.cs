// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    public static void ProfileReport(){
        FixtureInput.GuardBenchmark();
        Init();
        using var app=new Loot();
        Directory.CreateDirectory(app.reportFolder);
        app.CheckReading("report",true,0,0,Array.Empty<Entry>());
        var history=new List<Expedition>();
        string ledger=Path.Combine(app.reportFolder,"history.txt");
        File.WriteAllText(ledger,"");
        for(int i=0;i<60;i++){
            var row=new Expedition{id=$"Run-20251201-150000-{i:000}-abcd",result="Died",value=1500,seconds=231};
            history.Add(row);
            File.AppendAllText(ledger,row.Record()+Environment.NewLine);
        }
        Console.WriteLine("iteration,finishMs,flushMs,drawMs,encodeMs,pngBytes");
        for(int i=0;i<6;i++){
            app.logFile=Path.Combine(Path.GetDirectoryName(positionFile),"Logs",$"Run-20261219-220507-{i:000}-cc56.txt");
            app.runStarted=DateTime.UtcNow.AddSeconds(-199);
            app.reported=false;
            app.loot=0;
            app.netFinds.Clear();
            app.AddFind("Linseed Oil",6,33);
            app.AddFind("Copper Ore",5,15);
            app.AddFind("Bloat Spine",1,50);
            var outcome=i%2==0?DialogResult.No:DialogResult.Yes;
            long a=Stopwatch.GetTimestamp();
            app.FinishRun(outcome,DateTime.UtcNow);
            long b=Stopwatch.GetTimestamp();
            app.FlushPng();
            long c=Stopwatch.GetTimestamp();
            using var card=RunCard(app.detailRun,history);
            long d=Stopwatch.GetTimestamp();
            string other=app.lastReport+".reference";
            card.Save(other,System.Drawing.Imaging.ImageFormat.Png);
            long e=Stopwatch.GetTimestamp();
            var expected=File.ReadAllBytes(other);
            if(!expected.AsSpan().SequenceEqual(File.ReadAllBytes(app.lastReport)))throw new Exception("PNG changed");
            File.Delete(other);
            Console.WriteLine(FormattableString.Invariant($"{i},{Stopwatch.GetElapsedTime(a,b).TotalMilliseconds:F4},{Stopwatch.GetElapsedTime(b,c).TotalMilliseconds:F4},{Stopwatch.GetElapsedTime(c,d).TotalMilliseconds:F4},{Stopwatch.GetElapsedTime(d,e).TotalMilliseconds:F4},{expected.Length}"));
            history.Add(app.detailRun);
        }
        // Later time and party must win, even if the UI starts another run.
        var last=history[^1];
        history.RemoveAt(history.Count-1);
        app.QueuePng(app.lastReport,last,history);
        last.minutes=18;last.party=2;
        app.QueuePng(app.lastReport,last,history);
        using var expectedCard=RunCard(last,history);
        last.value=0;
        last.finds.Clear();
        history.Clear();
        app.FlushPng();
        using var encoded=new MemoryStream();
        expectedCard.Save(encoded,System.Drawing.Imaging.ImageFormat.Png);
        if(!encoded.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(app.lastReport)))
            throw new Exception("Stale export or shared state");
        using(var locked=new FileStream(app.lastReport,FileMode.Open,FileAccess.Read,FileShare.Read)){
            app.QueuePng(app.lastReport,last,history);
            app.FlushPng();
        }
        if(!encoded.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(app.lastReport)) ||
           Directory.GetFiles(app.reportFolder,"*.tmp").Length!=0)throw new Exception("Failed replacement damaged PNG");
    }
}
