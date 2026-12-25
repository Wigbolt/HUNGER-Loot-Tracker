// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Globalization;

partial class Loot
{
    sealed class DashboardGroup
    {
        public string name;
        public int count,wins;
        public long total;
    }

    sealed class DashboardStats
    {
        public int count,wins,streak,longest,partial;
        public long total,seconds;
        public long? average,perMinute;
        public Expedition best,fastest;
        public readonly List<DashboardGroup> maps=new(),groups=new();
    }

    static bool RunDate(Expedition run,out DateTime date)
    {
        date=default;
        return run.id is { Length: >=19 } && run.id.StartsWith("Run-",StringComparison.Ordinal) &&
            DateTime.TryParseExact(run.id.AsSpan(4,15),"yyyyMMdd-HHmmss",CultureInfo.InvariantCulture,
                DateTimeStyles.None,out date);
    }

    // The journal is newest first. Run IDs timestamp the local start of tracking.
    // Use elapsed wall time for the gap, even if the game reported fewer minutes.
    static List<Expedition> LatestSession(List<Expedition> journal,int offset=0)
    {
        if(offset>=journal.Count)return new();
        int n=1;
        if(RunDate(journal[offset],out var newer)){
            for(;offset+n<journal.Count;n++){
                var previous=journal[offset+n];
                if(!RunDate(previous,out var older) || older.Date!=newer.Date ||
                    (newer-older).TotalSeconds-previous.seconds>90*60)break;
                newer=older;
            }
        }
        return journal.GetRange(offset,n);
    }

    static DashboardStats Summarize(List<Expedition> runs)
    {
        var stats=new DashboardStats{count=runs.Count};
        static long Add(long sum,long amount)=>amount>long.MaxValue-sum?long.MaxValue:sum+amount;
        static void Include(List<DashboardGroup> list,string name,Expedition run)
        {
            foreach(var group in list){
                if(group.name!=name)continue;
                group.count++;
                if(run.result=="Extracted"){
                    group.wins++;
                    group.total=Add(group.total,run.value);
                }
                return;
            }
        }
        foreach(var name in new[]{Farm,Bridge,Forest,"Unknown"})stats.maps.Add(new(){name=name});
        foreach(var name in new[]{"Solo","Duo","Trio","Unknown"})stats.groups.Add(new(){name=name});
        // Feed the existing report calculations in chronological order without
        // copying the entire journal. Only extracted value counts as income.
        IEnumerable<Expedition> Chronological()
        {
            for(int i=runs.Count-1;i>=0;i--){
                var run=runs[i];
                Include(stats.maps,KnownMap(run.map)?run.map:"Unknown",run);
                Include(stats.groups,run.party is >=1 and <=3?PartyLabel(run.party):"Unknown",run);
                stats.seconds+=run.TimedSeconds;
                if(run.result=="Extracted"){
                    stats.total=Add(stats.total,run.value);
                    if(run.TimedSeconds>0 && (stats.fastest==null || run.TimedSeconds<stats.fastest.TimedSeconds))
                        stats.fastest=run;
                }
                yield return run;
            }
        }
        var history=new ExtractionStats(Chronological());
        stats.wins=history.wins;
        stats.partial=history.partial;
        stats.average=history.average;
        stats.perMinute=history.perMinute;
        stats.streak=history.streak;
        stats.longest=history.longest;
        stats.best=history.best;
        stats.maps.RemoveAll(g=>g.count==0);
        stats.groups.RemoveAll(g=>g.count==0);
        stats.maps.Sort((a,b)=>a.total!=b.total?b.total.CompareTo(a.total):string.CompareOrdinal(a.name,b.name));
        return stats;
    }
}
