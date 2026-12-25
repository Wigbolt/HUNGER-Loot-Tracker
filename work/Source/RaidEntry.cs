// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
global using static RaidMaps;
using System;

internal static class RaidMaps {
    internal const string Farm="Sarlat Farm",Bridge="Jacques Bridge",Forest="Sombre Forest";
    internal static bool KnownMap(string name)=>name==Farm || name==Bridge || name==Forest;
}

internal enum EntryPhase { Waiting, Searching, Found, Loading }
internal enum EntrySignal { Queue, Loading, Spawn }
internal sealed class RaidCycle
{
    public EntryPhase Phase { get; private set; }
    public string Status { get; private set; }="Waiting for spawn";
    public string LoadingMap {get;private set;}
    public void ShowLoading(string map){
        LoadingMap=map;
        Phase=EntryPhase.Loading;
        Status="Loading "+map;
    }
    DateTime queued,loading,seen;
    EntrySignal candidate;
    string candidateMap;
    int hits,turn;
    public void Interrupt() { hits=0; }
    public bool Searching=>Phase==EntryPhase.Searching;
    DateTime matchUntil;
    public void Found(DateTime now)
    {
        Phase=EntryPhase.Found;
        Status="Match found";
        matchUntil=now.AddMinutes(2);
    }
    public EntrySignal Next(DateTime now,bool advance=true)
    {
        if(hits>0 && (now-seen).TotalSeconds<1) return candidate;
        if((now-loading).TotalSeconds<90) return EntrySignal.Spawn;
        int next=turn+1;
        if(advance)turn=next;
        if(now<matchUntil || (now-queued).TotalMinutes<10)
            return next%2==0?EntrySignal.Loading:EntrySignal.Spawn;
        if(advance){Phase=EntryPhase.Waiting;Status="Waiting for spawn";}
        // Check the queue first, then alternate it with spawn and loading.
        return (next%4) switch { 2=>EntrySignal.Spawn,0=>EntrySignal.Loading,_=>EntrySignal.Queue };
    }
    public bool Observe(EntrySignal signal,bool match,DateTime now,string map=null)
    {
        if(!match || (signal!=EntrySignal.Queue && !KnownMap(map))) { Interrupt(); return false; }
        if(signal!=candidate || map!=candidateMap || now<seen || (now-seen).TotalSeconds>1) hits=0;
        if(hits>0 && (now-seen).TotalMilliseconds<90) return false;
        seen=now;
        candidate=signal;
        candidateMap=map;
        if(++hits<2) return false;
        Interrupt();
        if(signal==EntrySignal.Queue) {
            queued=now;
            Phase=EntryPhase.Searching;
            Status="Searching for a raid";
        } else if(signal==EntrySignal.Loading) {
            loading=now;
            ShowLoading(map);
        } else return true;
        return false;
    }
}

internal sealed class ReturnEvidence {
    DateTime returnSeen;
    public void ClearReturn()=>returnSeen=DateTime.MinValue;
    public bool Returning(bool match,DateTime now){
        bool confirmed=match && now>returnSeen && (now-returnSeen).TotalSeconds<=1;
        returnSeen=match?now:DateTime.MinValue;
        return confirmed;
    }
}
