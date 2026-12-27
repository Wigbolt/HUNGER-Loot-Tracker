// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
    static void CheckWriterExit(){
        string root=Path.Combine(AppContext.BaseDirectory,"writers");
        using var child=Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"RaidChecks.exe"),
            "--writer-checks"){UseShellExecute=false,CreateNoWindow=true});
        if(!child.WaitForExit(30000) || child.ExitCode!=0 ||
            !File.ReadAllText(Path.Combine(root,"last.txt")).Contains("FINAL CLI"))
            throw new Exception("CLI writer exit");
        using var image=new Bitmap(Directory.GetFiles(Path.Combine(root,"last"),"*.png").Single());
        if(image.GetPixel(0,0).ToArgb()!=Color.Coral.ToArgb())throw new Exception("Incomplete screenshot");
        Console.WriteLine("PASS writer pressure, session recovery, CLI and PNG exit");
    }

    bool ShotsFinished()=>Volatile.Read(ref pendingShots)==0;

    public static void CheckWriters(){
        FixtureInput.GuardBenchmark();
        string root=Path.Combine(AppContext.BaseDirectory,"writers");
        if(positionFile!=Path.Combine(root,"position.txt") || Directory.Exists(root))
            throw new Exception("Expected isolated writer paths");
        Directory.CreateDirectory(root);
        string logs=Path.Combine(root,"Logs");
        File.WriteAllText(logs,"blocked");
        try{_ = sessionDir.Value;throw new Exception("Expected directory failure");}
        catch(IOException){}
        File.Delete(logs);
        Directory.CreateDirectory(logs);
        string sessions=Path.Combine(logs,"Sessions");
        File.WriteAllText(sessions,"blocked");
        var perf=new HubPerformance();
        perf.Add("fixture",Stopwatch.GetTimestamp(),1);
        perf.Stop();
        perf.Drain();
        if(!perf.Failed || !Directory.GetFiles(logs,"Overlay-*.txt").Any(p=>File.ReadAllText(p).Contains("fixture")))
            throw new Exception("Archive failure suppressed latest performance log");
        File.Delete(sessions);
        for(int i=0;i<10;i++)Directory.CreateDirectory(Path.Combine(sessions,$"20000101-000000000-{i}"));
        var paths=new string[16];
        Parallel.For(0,paths.Length,i=>paths[i]=sessionDir.Value);
        if(paths.Distinct().Count()!=1 || Directory.GetDirectories(sessions).Length!=8)
            throw new Exception("Session recovery or retention");

        Init();
        using var owner=new PreviewLauncher{marketSnapshot=new()};
        var writer=owner.hubPerf;
        writer.Drain();
        writer.Enqueue(()=>throw new System.Security.SecurityException());
        writer.Drain();
        if(!writer.Failed)throw new Exception("Unreported writer failure");
        using var entered=new ManualResetEventSlim();
        using var release=new ManualResetEventSlim();
        writer.Enqueue(()=>{
            entered.Set();
            release.Wait(10000);
            throw new System.Security.SecurityException();
        });
        if(!entered.Wait(5000))throw new Exception("Writer startup");
        int writes=0;
        try{
            for(int i=0;i<2048;i++)writer.Enqueue(()=>Interlocked.Increment(ref writes));
            StorageSave first=null;
            for(int i=1;i<=4;i++)foreach(bool weapons in new[]{false,true}){
                var scan=new Storage{Seen=DateTime.Today.AddDays(i==1?-1:0),Capacity=80,Used=1};
                scan.Slots[1]=new Stock("Flour",1,i+(weapons?10:0));
                owner.RecordStorage(scan,weapons);
                first??=owner.generalSave;
            }
            if(first.Status!=StorageSave.State.Superseded)throw new Exception("Stale save queued");
        }finally{release.Set();}
        writer.Drain();
        writer.Enqueue(()=>Interlocked.Increment(ref writes));
        writer.Drain();
        if(!writer.Failed || writes!=2049)throw new Exception("Writer recovery");
        foreach(bool weapons in new[]{false,true}){
            if((weapons?owner.weaponSave:owner.generalSave).Status!=StorageSave.State.Saved)
                throw new Exception("Missing save completion");
            var saved=weapons?Storage.LoadWeapons():Storage.Load();
            int extra=weapons?10:0;
            if(saved.Vendor!=4+extra || !saved.History.Select(v=>v.Vendor).SequenceEqual(new long[]{1+extra,4+extra}))
                throw new Exception("Latest stash or history lost");
        }

        owner.logFile=Path.Combine(root,"last.txt");
        writer.Enqueue(()=>Thread.Sleep(200));
        owner.WriteLog("FINAL CLI");
        owner.RunScreenshots([]);
        if(!File.ReadAllText(owner.logFile).Contains("FINAL CLI"))throw new Exception("CLI returned before drain");
        owner.captureIssues.Checked=true;
        using var frame=new Bitmap(2560,1440);
        frame.SetPixel(0,0,Color.Coral);
        File.WriteAllText(owner.IssueFolder,"blocked");
        owner.SaveShot(new PanelShot{image=frame,time=DateTime.UtcNow},"failure");
        if(!SpinWait.SpinUntil(owner.ShotsFinished,5000))
            throw new Exception("Failed screenshot still pending");
        File.Delete(owner.IssueFolder);
        owner.SaveShot(new PanelShot{image=frame,time=DateTime.UtcNow},"exit");
        // Exit with an encoder still running. The parent verifies the actual file.
    }
}
