// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;

partial class Loot
{
    // LOOT_REPLAY_INDEX points to an opt-in replay.tsv beside the cropped PNGs.
    // The last two columns can be labelled by hand with a verified catalogue
    // name and raw counter (or - to leave either unchecked). Never trust guesses.
    static int ReplayDiagnostics(string path,bool quiet=false)
    {
        int samples=0, changed=0, failed=0;
        foreach(string row in File.ReadLines(path)) {
            var fields=row.Split('\t');
            if(fields.Length!=6 || !Regex.IsMatch(fields[0],@"\A[0-9A-Za-z-]+\.png\z"))
                throw new InvalidDataException("Invalid diagnostic row");
            using var crop=new Bitmap(Path.Combine(Path.GetDirectoryName(path),fields[0]));
            bool coin=crop.Size==new Size(47,29);
            bool wide=crop.Size==new Size(218,106);
            if(!coin && !wide && crop.Size!=new Size(106,106))
                throw new InvalidDataException("Unexpected diagnostic dimensions");
            if(bool.Parse(fields[2]))crop.Tag=crop.Size;
            string name=coin?"coin":Identify(crop,0,0,IconFeatures(crop,0,0,wide),
                wide:wide,container:bool.Parse(fields[1]))?.name??"unknown";
            string count=wide?"-":Amount(crop,coin?0:74,coin?0:77,coin).ToString();
            bool different=coin?!fields[3].EndsWith(" coin="+count,StringComparison.Ordinal):
                !fields[3].Contains(" accepted="+name+" edge=") ||
                (!wide && !fields[3].EndsWith(" counterRead="+count,StringComparison.Ordinal));
            bool mismatch=(fields[4]!="-" && fields[4]!=name) || (fields[5]!="-" && fields[5]!=count);
            if(!quiet && (different || mismatch))Console.WriteLine($"{fields[0]} {fields[3]} => {name} counter={count}");
            if(different)changed++;
            if(mismatch)failed++;
            samples++;
        }
        if(!quiet)Console.WriteLine($"Diagnostic samples {samples}, changed {changed}, label mismatches {failed}");
        if(failed!=0)throw new InvalidDataException("Verified diagnostic labels changed");
        return samples;
    }

    static void CheckDiagnosticReplay()
    {
        using var app=new Loot();
        using var b=new Bitmap(512,512);
        app.liveFrame=b;
        app.timingMode=10;
        app.BeginLog();
        var path=Path.Combine(app.IssueFolder,"replay.tsv");
        var region=new Rectangle(50,60,106,106);
        app.Diagnose(region,"container","manual",true);
        if(File.Exists(path))throw new Exception("Opted out replay");
        app.captureIssues.Checked=true;
        for(int i=1;i<=3;i++) {
            app.diagnosticFrame=i;
            app.Diagnose(region,"container","unknown");
        }
        b.Tag=b.Size;
        app.timingMode=12;
        app.Diagnose(new Rectangle(0,0,218,106),"slot-100","manual",true);
        app.Diagnose(new Rectangle(0,0,47,29),"coin-1","manual",true);
        var rows=File.ReadAllLines(path);
        if(rows.Length!=3 || !rows[0].Contains("\tTrue\tFalse\t") ||
           !rows[1].Contains("\tFalse\tTrue\t") || ReplayDiagnostics(path)!=3)
            throw new Exception("Diagnostic opt-in, context or deduplication");
        File.WriteAllText(path,rows[0][..^3]+"Woodchips\t-");
        bool rejected=false;
        try { ReplayDiagnostics(path,true); } catch(InvalidDataException) { rejected=true; }
        if(!rejected)throw new Exception("Missed bad diagnostic label");
        app.liveFrame=null;
        var optional=Environment.GetEnvironmentVariable("LOOT_REPLAY_INDEX");
        if(!string.IsNullOrEmpty(optional))ReplayDiagnostics(Path.GetFullPath(optional));
        Console.WriteLine("PASS offline diagnostic crop replay and verified label guard");
    }
}
