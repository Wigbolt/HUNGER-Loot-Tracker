// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    // Keep an unterminated or interrupted last row separate from the new raid.
    // Check and append under one writer lock without rewriting earlier history.
    static void AppendRun(string path,Expedition run)
    {
        using var file=new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read);
        bool separate=false;
        if(file.Length>0){
            file.Seek(-1,SeekOrigin.End);
            int last=file.ReadByte();
            separate=last!='\n' && last!='\r';
        }
        using var writer=new StreamWriter(file);
        if(separate)writer.WriteLine();
        writer.WriteLine(run.Record());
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
    void RefreshJournal()
    {
        journal.Clear();
        journalError=false;
        try { journal.AddRange(ReadHistory(Path.Combine(reportFolder,"history.txt"))); }
        catch(IOException) { journalError=true; }
        catch(UnauthorizedAccessException) { journalError=true; }
        lifetime=new ExtractionStats(journal);
        journal.Reverse();
        foreach(var run in journal) ReadDetails(run);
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
