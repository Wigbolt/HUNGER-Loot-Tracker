// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Loot {
    // Keep an unterminated or interrupted last row separate from the new raid.
    // Check and append under one writer lock without rewriting earlier history.
    static bool AppendRun(string path,Expedition run)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        using var file=new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read);
        bool separate=false;
        if(file.Length>0){
            // ReadHistory hides duplicate IDs. Check the physical rows while holding
            // the writer lock, including a complete final record without a newline.
            using var reader=new StreamReader(file,leaveOpen:true);
            string prefix=run.id+"|";
            while(reader.ReadLine() is string line){
                if(!line.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
                if(line==run.Record())return false;
                if(Expedition.Parse(line)!=null)
                    throw new InvalidDataException("A different result already exists for this raid.");
            }
            file.Seek(-1,SeekOrigin.End);
            int last=file.ReadByte();
            separate=last!='\n' && last!='\r';
        }
        using var writer=new StreamWriter(file);
        if(separate)writer.WriteLine();
        writer.WriteLine(run.Record());
        return true;
    }

    // Standalone callers without a message loop must finish inline. In the app,
    // only the file work runs off-thread. The continuation owns the UI state.
    static Task<T> HistoryIO<T>(Func<T> action)=>
        Application.MessageLoop ? Task.Run(action) : Task.FromResult(action());

    async Task<bool> PublishRun(Expedition run,DialogResult choice)
    {
        string path=Path.Combine(reportFolder,"history.txt");
        for(int attempt=0;;attempt++){
            try { return await HistoryIO(()=>AppendRun(path,run)); }
            catch(IOException ex) when(Application.MessageLoop && attempt<3 && (ex.HResult & 0xffff) is 32 or 33){
                // Sharing/lock violations only. No UI wait or scanner-driven retry.
                WriteLog("HISTORY BUSY  retry "+(attempt+1)+" for "+run.id);
                await Task.Delay(125<<attempt);
                if(IsDisposed || Disposing || run.id!=Path.GetFileNameWithoutExtension(logFile))
                    throw new OperationCanceledException("Raid changed during save.");
            }
            catch {
                // A failed append must allow a fresh three-sample confirmation,
                // including a failed XP banner after a death (both count as No).
                if(run.id==Path.GetFileNameWithoutExtension(logFile)){
                    resultSequence.Clear();
                    if(resultSequence.prompted==choice)resultSequence.prompted=DialogResult.None;
                    nextResultProbe=DateTime.UtcNow.AddSeconds(1);
                }
                throw;
            }
        }
    }

    static List<Expedition> ReadHistory(string path)
    {
        var runs=new List<Expedition>();
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if(File.Exists(path)) foreach(string line in File.ReadLines(path)) {
            var r=Expedition.Parse(line);
            if(r==null || r.value<0 || r.pouch<0 || r.pouch>r.value || r.seconds<0 ||
               (r.result!="Extracted" && r.result!="Died") ||
               !System.Text.RegularExpressions.Regex.IsMatch(r.id,@"^Run-[0-9a-fA-F-]+$") || !seen.Add(r.id)) continue;
            LoadGameTime(Path.GetDirectoryName(path),r);
            runs.Add(r);
        }
        return runs;
    }
    void ReadNote(Expedition r)
    {
        if(r==null || !r.partial || r.note!=null) return;
        try {
            string path=Path.Combine(Path.GetDirectoryName(reportFolder),"Logs",r.id+".txt");
            if(!File.Exists(path)) return;
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)) {
                file.Position=Math.Max(0,file.Length-8192);
                using(var reader=new StreamReader(file)) {
                    string line;
                    while((line=reader.ReadLine())!=null) {
                        int pos=line.IndexOf("  VALUE NOTE  ",StringComparison.Ordinal);
                        if(pos>=0) r.note=line.Substring(pos+"  VALUE NOTE  ".Length);
                    }
                }
            }
        } catch(IOException) { }
          catch(UnauthorizedAccessException) { }
    }
    List<Expedition> LoadJournal()
    {
        try {
            var rows=ReadHistory(Path.Combine(reportFolder,"history.txt"));
            foreach(var run in rows)ReadDetails(run);
            return rows;
        }
        catch(IOException) { return null; }
        catch(UnauthorizedAccessException) { return null; }
    }
    // The journal is newest first. A restored row may already have newer neighbours.
    List<Expedition> EarlierRaids(Expedition run)=>EarlierRaids(journal.FindIndex(r=>r.id==run.id));
    List<Expedition> EarlierRaids(int index)
    {
        if(index<0)return [];
        var prior=journal.GetRange(index+1,journal.Count-index-1);
        prior.Reverse();
        return prior;
    }

    void RefreshJournal()=>ApplyJournal(LoadJournal());
    void ApplyJournal(List<Expedition> rows,Expedition saved=null)
    {
        journalError=rows==null;
        if(journalError && saved==null && journal.Count>0)return;
        if(journalError && saved!=null){
            // A completed bare record can predate other raids. Keep its original position.
            rows=new List<Expedition>(journal);
            rows.Reverse();
            int index=rows.FindIndex(r=>string.Equals(r.id,saved.id,StringComparison.OrdinalIgnoreCase));
            if(index<0)rows.Add(SnapshotReport(saved));
            else rows[index]=SnapshotReport(saved);
        }
        journal.Clear();
        if(rows!=null)journal.AddRange(rows);
        lifetime=new ExtractionStats(journal);
        journal.Reverse();
        ReadNote(lifetime.best);
        for(int i=0;i<Math.Min(reports.Length,journal.Count);i++)ReadNote(journal[i]);
        RefreshStats();
    }
    static void RecoverFinds(Expedition run,string log,out string boxed)
    {
        boxed=null;
        string candidate=null;
        int inBox=0;
        if(run.value<=run.pouch || !File.Exists(log)) return;
        var baseline=new Dictionary<string,int>();
        var final=new Dictionary<string,FindValue>();
        var slot=new System.Text.RegularExpressions.Regex(@"^  SLOT [^|]+ \| (.+) x (\d+) @ (\d+)c \|");
        bool initial=false,started=false,complete=false,invalid=false;
        try {
            foreach(string line in File.ReadLines(log)) {
                if(line.EndsWith("  REPORT "+run.Record(),StringComparison.Ordinal)) { complete=true; break; }
                if(line.Contains("  inventory=") && line.Contains("  loot=")) {
                    initial=line.Contains("  BASELINE  ");
                    if(initial) { baseline.Clear(); started=true; }
                    invalid=false;
                    final.Clear();
                    candidate=null;
                }
                if(!started || !line.StartsWith("  SLOT ")) continue;
                // Partial runs exclude unpriced slots. The known items must still reconcile exactly.
                if(run.partial && !initial && line.Contains(" | Unknown x ") && line.EndsWith(" @ ?c | Check")) continue;
                var m=slot.Match(line);
                int n,price;
                if(!m.Success || !int.TryParse(m.Groups[2].Value,out n) || n>9999 ||
                    !int.TryParse(m.Groups[3].Value,out price) || price>10000000) {
                    if(initial) return;
                    invalid=true;
                    continue;
                }
                string name=m.Groups[1].Value;
                if(line.StartsWith("  SLOT L |") || line.StartsWith("  SLOT L* |")){candidate=name;inBox=n;}
                int prior;
                baseline.TryGetValue(name,out prior);
                if(initial) { baseline[name]=prior+n; continue; }
                FindValue item;
                if(!final.TryGetValue(name,out item)) final[name]=item=new FindValue{name=name,quantity=-prior};
                int added=Math.Max(0,n+Math.Min(0,item.quantity));
                item.quantity+=n;
                item.value+=(long)added*price;
            }
        } catch(IOException) { return; }
          catch(UnauthorizedAccessException) { return; }
        long sum=0;
        foreach(var item in final.Values) sum+=item.value;
        if(invalid || !complete || sum!=run.value-run.pouch) return;
        foreach(var item in final.Values) if(item.value>0) run.finds.Add(item);
        if(candidate!=null && run.protectedLoot>0 && final.TryGetValue(candidate,out var found) &&
           ReportCalculations.Protected(inBox,baseline.GetValueOrDefault(candidate),found.quantity,
               found.value,run.value-run.pouch)==run.protectedLoot)boxed=candidate;
    }
}
