// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

partial class Loot {
    public static int CheckStorageAtomicity(){
        FixtureInput.GuardBenchmark();
        if(Storage.FileName!=Path.Combine(AppContext.BaseDirectory,"atomic","general-storage.json") || File.Exists(Storage.FileName))
            throw new InvalidOperationException("Expected a fresh storage test directory.");
        Init();
        using var app=new PreviewLauncher{marketSnapshot=new()};
        int cases=0,failed=0;
        const int price=74;
        static Shelf Page(int[] units)=>new(units.Length,80,units.Select((n,i)=>(n,i))
            .ToDictionary(p=>9+p.i,p=>new Stock("Saffron Flower",p.n,price)));
        static string Slots(Storage s)=>string.Join(",",s.Slots.OrderBy(p=>p.Key).Select(p=>p.Value.Units));
        void Run(string name,int[] start,int[] finish,params int[][] transient){
            cases++;
            app.storage=new();
            var scan=new StorageScan();
            bool ok=true;
            int frame=0;
            void Step(int[] read,int[] expected,bool publish){
                frame++;
                bool changed=scan.Merge(Page(read));
                if(changed){
                    app.RecordStorage(scan.Current);
                    app.hubPerf.Drain();
                    if(app.hubPerf.Failed)throw new IOException("Storage write failed");
                }
                if(expected==null && !changed)return;
                var disk=Storage.Load();
                var daily=disk.History.LastOrDefault();
                bool Matches(Storage s)=>expected!=null && s.Complete && s.Used==expected.Length &&
                    s.Cached.Count==0 && Page(expected).Read.All(p=>s.Slots.GetValueOrDefault(p.Key)==p.Value);
                bool valid=changed==publish && Matches(disk) && Matches(app.storage) &&
                    daily?.Vendor==expected.Sum()*price && daily.Used==expected.Length;
                ok&=valid;
                Console.WriteLine($"{name} #{frame} read={string.Join(",",read)} published={changed} disk={Slots(disk)} day={daily?.Vendor} expected={string.Join(",",expected??[])} {(valid?"ok":"FAIL")}");
            }
            Step(start,null,false);
            Step(start,start,true);
            foreach(var read in transient){
                if(read==null){
                    app.storage=Storage.Load();
                    scan=new StorageScan(saved:app.storage);
                    Console.WriteLine($"{name} reopen={Slots(app.storage)} day={app.storage.History.Last().Vendor}");
                }else Step(read,start,false);
            }
            Step(finish,start,false);
            Step(finish,finish,true);
            Step(finish,finish,false);
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} {name}");
        }
        Run("leading",[3,15],[15,3],[15,15]);
        Run("leading-reverse",[15,3],[3,15],[3,3]);
        Run("moving-count",[3,15],[15,3],[15,15],[15,9],[15,6]);
        Run("two-swaps",[3,15,7,11],[15,3,11,7],[15,15,11,11]);
        Run("third-unchanged",[3,15,15],[15,3,15],[15,15,15]);
        Run("three-cycle",[3,15,7],[15,7,3],[15,15,7]);
        Run("third-added",[3,15],[3,15,15]);
        Run("real-increase",[3,15,7],[15,15,7]);
        Run("real-decrease",[15,15,7],[3,15,7]);
        Run("reopen-before-confirm",[3,15],[15,3],[15,15],null);
        // Both slots remain visible. One returns to its old count for just one read.
        Run("lost-low",[3,15],[15,3],[15,3],[15,15]);
        Run("lost-high",[15,3],[3,15],[3,15],[3,3]);
        Run("lost-with-third",[3,15,15],[15,3,15],[15,3,15],[15,15,15]);
        Run("lost-reopen",[3,15],[15,3],[15,3],[15,15],null);
        Console.WriteLine($"StorageAtomic passed={cases-failed}/{cases} failed={failed}");
        return failed==0?0:1;
    }
}
