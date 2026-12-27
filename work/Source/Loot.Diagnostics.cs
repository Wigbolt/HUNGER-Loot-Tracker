// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    // Startup and preference failures only. Never include a path or contents.
    static readonly HashSet<string> reportedFailures=new();
    static void WarnOnce(string operation,Exception error){
        lock(reportedFailures){
            if(!reportedFailures.Add(operation))return;
        }
        System.Diagnostics.Trace.WriteLine(operation+" unavailable ("+error.GetType().Name+")");
    }
    // Identifies compiled module contents across sessions, including same-version hotfixes.
    internal static string BuildIdentity=>Application.ProductVersion+" mvid="+typeof(Loot).Module.ModuleVersionId.ToString("N");
    void WriteLog(string line)
    {
        long tick=System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            if (logFile == null)
                return;
            string path=logFile;
            string message=DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+"  "+line+Environment.NewLine;
            hubPerf.Enqueue(()=>File.AppendAllText(path,message));
            if(hubPerf.Failed){
                logLabel.Text=generalSave?.Status==StorageSave.State.Failed || weaponSave?.Status==StorageSave.State.Failed ?
                    "Could not save stash data." : "Some log entries could not be saved.";
                logLabel.ForeColor=Color.Salmon;
            }
        } finally { if(scanning)cost.Io+=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds; }
    }
    void BeginLog()
    {
        FlushPanels();
        panelMeter.NewRaid();
        if (logFile != null)
            WriteLog("END  New run requested");
        logFile = Path.Combine(Path.GetDirectoryName(positionFile), "Logs",
                               "Run-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" +
                                   Guid.NewGuid().ToString("N").Substring(0, 4) + ".txt");
        lastHover = "";
        ClearShots();
        shotCount=0;
        savedIssues.Clear();
        misses.Clear();
        autoCrops = 0;
        reported = false;
        timings.Clear();
        scanWindow=default;
        lastIssue.Clear();
        visibleSlots.Clear();
        captureFailed = false;
        observed = null;
        lastNotice = "";
        logLabel.ForeColor = Muted;
        logLabel.Text = "Ctrl + F10   Mark     ·     Ctrl + F11   End raid";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logFile));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            WarnOnce("Log directory",e);
        }
        WriteLog("START  HUNGER "+BuildIdentity+" | Backpack + pouch + lockbox + sling + toolbelt + equipment | All prices in copper. Changes are " +
                 "observations, not " + "confirmed actions.");
        WriteLog($"SCAN CONFIG dxgi={useDxgi} adaptive={useAdaptive} prepare={usePrepare} renderer={hud.Renderer}");
    }
    void LogReading(int issues, bool estimated)
    {
        var s = new System.Text.StringBuilder();
        s.Append(origin + "  " + summary.Text.Replace("\n", "  ").Replace("\r", "") + "  inventory=" + total +
                 "  loot=" + (start == null ? "pending" : loot.ToString()) + "  unresolved=" + issues +
                 (estimated ? "  estimated" : ""));
        s.AppendLine().Append("  POUCH  " + money[0].Text + "g " + money[1].Text + "s " + money[2].Text + "c");
        long pouchGain = waitingPouch ? 0 : Math.Max(0, cash - initialCash);
        s.AppendLine().Append("  BREAKDOWN  items=" + (loot - pouchGain) + "c pouch=" + pouchGain + "c balance=" +
                              cash + "c baseline=" + (waitingPouch ? "pending" : initialCash + "c") + " sling=" +
                              (data.cachedSling    ? "cached"
                               : data.slingVisible ? "full"
                                                   : "unavailable"));
        if(data.gearPartial) {
            s.AppendLine().Append("  GEAR PARTIAL  Unreadable:");
            for(int i=0;i<15;i++) if((data.unreadGear & (1<<i))!=0) s.Append(" "+GearLabel(i));
        }
        if (!pouchKnown)
            s.AppendLine().Append("  POUCH HELD  " + cash + "c | items still active");
        bool edit = origin == "EDIT" || origin == "FILE" || origin == "BASELINE";
        if (issues == 0 && observed != null && !edit)
        {
            var names = new SortedSet<string>(observed.Keys);
            names.UnionWith(counts.Keys);
            foreach (string name in names)
            {
                int a, b;
                observed.TryGetValue(name, out a);
                counts.TryGetValue(name, out b);
                if (a != b)
                    s.AppendLine().Append("  " + (a < b ? "ADDED +" : "REMOVED -") + Math.Abs(b - a) + " " + name +
                                          " (" + a + " -> " + b + ")");
            }
            s.AppendLine().Append("  CHANGE  pouch=" + (cash - priorCash) + "c  loot=" + (loot - priorLoot) + "c");
        }
        else if (issues > 0)
            s.AppendLine().Append(
                "  PARTIAL  No deltas inferred. Next complete scan compares against last complete reading.");
        foreach (var row in lines)
        {
            s.AppendLine().Append("  SLOT " + row.Slot + " | " + row.Name + " x " +
                                  row.Quantity + " @ " + row.Price + "c | " + row.Value);
        }
        if (origin == "FILE")
            observed = null;
        else if (issues == 0 && start != null)
        {
            observed = new Dictionary<string, int>(counts);
            priorCash = cash;
            priorLoot = loot;
        }
        WriteLog(s.ToString());
        lastNotice = "";
        origin = "EDIT";
    }
}
