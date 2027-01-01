// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Threading;

partial class Loot
{
    void CheckShots(int expected,string scenario)
    {
        if(!SpinWait.SpinUntil(delegate { return Interlocked.CompareExchange(ref pendingShots,0,0)==0; },10000))
            throw new Exception("Diagnostic writer timeout " + scenario);
        int files=Directory.Exists(IssueFolder)?Directory.GetFiles(IssueFolder,"*-frame*.png").Length:0;
        if(shotCount!=expected || files!=expected)
            throw new Exception(scenario+" expected "+expected+" saved "+files+" queued "+shotCount);
    }

    public static void CheckDiagnostics()
    {
        using(var app=new Loot())
        using(var frame=new Bitmap(2560,1440)) {
            var now=DateTime.UtcNow;
            app.liveFrame=frame;
            app.currentPanel=true;
            app.RememberPanel(false,now);
            app.captureIssues.Checked=true;
            app.SaveRecent();
            app.CheckShots(0,"disabled capture");
            Directory.CreateDirectory(app.IssueFolder);
            app.IndexUnknown("candidate=Apple Pie similarity=0.5 accepted=unknown","first.png");
            app.IndexUnknown("candidate=Apple Pie similarity=0.6 accepted=unknown","second.png");
            app.IndexUnknown("candidate=Apple Pie similarity=0.9 accepted=Apple Pie","known.png");
            if(!File.ReadAllText(Path.Combine(app.IssueFolder,"unknown-items.txt")).Contains("2  Apple Pie"))
                throw new Exception("Unknown review count");

            app.currentPanel=true;
            frame.SetPixel(450,600,Color.Coral);
            app.RememberPanel(false,now);
            frame.SetPixel(450,600,Color.Gray);
            app.diagnosticFrame++;
            app.RememberPanel(true,now);
            app.currentPanel=false;
            app.liveFrame=null;
            app.MarkIssue();
            app.MarkIssue();
            app.CheckShots(2,"mark after closing both panels, including repeat");
            using(var image=new Bitmap(Directory.GetFiles(app.IssueFolder,"*container*.png")[0]))
                if(image.GetPixel(450,600).ToArgb()!=Color.Coral.ToArgb())
                    throw new Exception("Container pixels overwritten by inventory");

            app.liveFrame=frame;
            app.currentPanel=true;
            app.diagnosticFrame++;
            app.RememberPanel(false,now.AddSeconds(1));
            app.ExpireShots(now.AddSeconds(62));
            app.SaveRecent();
            app.CheckShots(2,"expired buffer");

            app.BeginLog();
            app.currentPanel=true;
            app.hoverReason="unmatched";
            for(int i=0;i<3;i++) {
                app.diagnosticFrame++;
                app.RememberPanel(false,now.AddMilliseconds(i*100));
                if(i<2) app.CheckShots(0,"transient hover");
            }
            app.CheckShots(2,"repeated hover and prior context");
            app.diagnosticFrame++;
            app.frameProblem="container unknown";
            app.RememberPanel(false,now.AddSeconds(1));
            app.CheckShots(2,"automatic cooldown");
            app.BeginLog();
            app.SaveRecent();
            app.CheckShots(0,"new expedition");

            app.currentPanel=true;
            app.RememberPanel(true,now);
            app.captureIssues.Checked=false;
            app.captureIssues.Checked=true;
            app.SaveRecent();
            app.CheckShots(0,"cleared on opt-out");

            app.currentPanel=true;
            app.hoverReason="idle";
            var region=new Rectangle(216,398,106,106);
            for(int i=0;i<2;i++) {
                app.diagnosticFrame++;
                app.ObserveContainer(region,"unknown");
                app.RememberPanel(false,now.AddMilliseconds(i*100));
                if(i==0) app.CheckShots(0,"single unknown");
            }
            app.CheckShots(2,"repeated container miss and prior context");
            if(app.savedIssues.Count!=1) throw new Exception("Missing crop alongside panel shots");
            app.ClearShots();
            app.liveFrame=null;
        }
        Console.WriteLine("PASS diagnostic opt-in, delayed marks, duplicate suppression, expiry, automatic capture and reset");
    }
}
