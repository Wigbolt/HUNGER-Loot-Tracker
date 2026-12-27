// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Globalization;

partial class Loot
{
    static string CaptureSource(bool hasFrame,string status)=>
        hasFrame?(status=="reuse"?"reuse":"dxgi"):status??"gdi";
    // One small rolling text file. No input, item or window titles.
    readonly HubPerformance hubPerf=new();
    sealed class HubPerformance
    {
        readonly double[] scan=new double[35], capture=new double[35];
        string key;
        int n,reads,reused,totalCommits,totalUploads;
        readonly double[] dxgi=new double[35];
        public string Source;
        public double DxgiMs;
        double gap;
        long last;
        bool started;
        public int Calls,Maps,Bytes;
        int maps;
        long bytes;
        static string profile=>Bench;
        public static string TraceName(string type)=>profile==null?$"Overlay-{type}.txt":$"Overlay-{type}-{profile}.txt";
        readonly Queue<(Action log,string file)> pending=new();
        // One queue entry per tab. Replacing its payload keeps the latest scan
        // eligible even when all diagnostic slots are taken.
        readonly Dictionary<string,StorageSave> saves=new();
        Task writer=Task.CompletedTask;
        bool active;
        public volatile bool Failed;
        public void Enqueue(Action save){
            lock(pending){
                if(pending.Count-saves.Count>=2048){Failed=true;return;}
                pending.Enqueue((save,null));
                StartWriter();
            }
        }
        public void SaveStorage(string file,StorageSave job){
            lock(pending){
                if(!saves.ContainsKey(file))pending.Enqueue((null,file));
                else saves[file].Status=StorageSave.State.Superseded;
                saves[file]=job;
                StartWriter();
            }
        }
        void StartWriter(){
            if(active)return;
            writer=Task.Run(WritePending);
            active=true;
        }
        void WritePending(){
            try{
                while(true){
                    Action save;
                    lock(pending){
                        if(!pending.TryDequeue(out var entry))return;
                        save=entry.log;
                        if(entry.file!=null){
                            saves.Remove(entry.file,out var job);
                            save=job.Write;
                        }
                    }
                    try{save();}
                    catch(Exception){Failed=true;}
                }
            }finally{
                lock(pending){
                    active=false;
                    if(pending.Count>0)StartWriter();
                }
            }
        }
        public void Drain(){
            while(true){
                Task last;
                lock(pending){
                    if(!active)return;
                    last=writer;
                }
                last.GetAwaiter().GetResult();
            }
        }
        public double Milliseconds,FlushMs;
        public void Begin(){ Calls=Maps=Bytes=0; Milliseconds=DxgiMs=FlushMs=0; Source=null; }
        public void Add(string group,long tick,double elapsed,int commits=0,int uploads=0)
        {
            if(group!=key){
                Flush();
                last=0;
                key=group;
            }
            totalCommits=commits;
            totalUploads=uploads;
            if(last!=0)gap=Math.Max(gap,Stopwatch.GetElapsedTime(last,tick).TotalMilliseconds);
            last=tick;
            if(Source=="reuse")reused++;
            dxgi[n]=DxgiMs;
            scan[n]=elapsed;
            capture[n++]=Milliseconds;
            reads+=Calls;
            maps+=Maps;
            bytes+=Bytes;
            if(n==scan.Length)Flush();
        }
        public void Stop(){ Flush();last=0;key=null; }
        public string Summary()
        {
            if(n==0)return "";
            Array.Sort(dxgi,0,n);
            Array.Sort(scan,0,n);
            Array.Sort(capture,0,n);
            int p=(int)Math.Ceiling(n*.95)-1;
            return FormattableString.Invariant($"{key} scans={n} gdiCalls={reads} gdiP95Ms={capture[p]:F2} gdiMaxMs={capture[n-1]:F2} scanP50Ms={scan[(n-1)/2]:F2} scanP95Ms={scan[p]:F2} scanMaxMs={scan[n-1]:F2} maxScanGapMs={gap:F2} dxgiP95Ms={dxgi[p]:F2} dxgiMaxMs={dxgi[n-1]:F2} reused={reused} hudCommitsTotal={totalCommits} hudUploadsTotal={totalUploads} maps={maps} dxgiBytes={bytes}");
        }
        void Flush()
        {
            if(n==0)return;
            long begin=Stopwatch.GetTimestamp();
            try {
                var folder=Path.Combine(Path.GetDirectoryName(positionFile),"Logs");
                var path=Path.Combine(folder,profile==null?"Overlay-performance.txt":$"Overlay-test-{profile}.txt");
                var stamp=DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz",CultureInfo.InvariantCulture);
                string body=stamp+" "+Summary()+Environment.NewLine;
                Enqueue(()=>{
                    Directory.CreateDirectory(folder);
                    bool reset=File.Exists(path) && new FileInfo(path).Length>=256*1024;
                    string header=null;
                    string Header()=>header??=$"--- {stamp} build={BuildIdentity} {DisplayTiming()} slowMs={SlowMs} profile={profile??"normal"} timings=Buddy-only ---\n";
                    if(reset)File.WriteAllText(path,Header()+body);
                    else File.AppendAllText(path,(started?"":Header())+body);
                    started=true;
                    var session=Path.Combine(sessionDir.Value,Path.GetFileName(path));
                    if(!File.Exists(session) || new FileInfo(session).Length>=256*1024)File.WriteAllText(session,Header()+body);
                    else File.AppendAllText(session,body);
                });
            } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
            FlushMs+=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            n=reads=reused=maps=0;
            bytes=0;
            gap=0;
        }

    }
}
