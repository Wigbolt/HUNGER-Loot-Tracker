// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    static readonly string Bench=Environment.GetEnvironmentVariable("LOOT_BENCH") switch {
        "A" or "B" or "C" or "D" or "F" or "G" => Environment.GetEnvironmentVariable("LOOT_BENCH"),
        _=>null
    };
    static int TraceLimit(string profile,string value)=>profile==null?25:
        int.TryParse(value,out int n) && n>=1 && n<=1000?n:8;
    static readonly int SlowMs=TraceLimit(Bench,Environment.GetEnvironmentVariable("LOOT_TRACE_MS"));

    // This entry point creates no Loot form, Scanner, game hooks or network clients.
    static void RunStaticHud(Func<bool> hasFocus=null,int durationMs=90000){
        using var context=new ApplicationContext();
        using var timer=new System.Windows.Forms.Timer{Interval=250};
        using var panel=new Hud{message="Likely Château"};
        panel.Location=Hud.DefaultAnchor(Screen.PrimaryScreen.Bounds,panel.Size);
        var folder=Path.Combine(Path.GetDirectoryName(positionFile),"Logs");
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,"Overlay-test-G.txt");
        void Record(string state){
            string line=$"{DateTimeOffset.Now:O} qpc={Stopwatch.GetTimestamp()} hz={Stopwatch.Frequency} profile=G {state} source=off scans=0 hud={panel.Visible} renderer={panel.Renderer} gpu={panel.Adapter} commits={panel.Commits} uploads={panel.Uploads}";
            File.AppendAllText(file,line+Environment.NewLine);
            try{File.AppendAllText(Path.Combine(sessionDir.Value,Path.GetFileName(file)),line+Environment.NewLine);}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        }
        Record($"waiting build={Application.ProductVersion} {DisplayTiming()}");
        long deadline=Environment.TickCount64+120000;
        bool started=false;
        timer.Tick+=delegate{
            if(Environment.TickCount64>=deadline || panel.Failure!=null){
                Record(panel.Failure!=null?"invalid-renderer":started?"finished":"no-game");
                if(!started || panel.Failure!=null || panel.Commits==0)Environment.ExitCode=3;
                context.ExitThread();
                return;
            }
            bool focused=hasFocus?.Invoke()??HungerFocused(GetForegroundWindow());
            if(focused==panel.Visible)return;
            if(focused){
                panel.Show();
                panel.Update();
                if(!started)deadline=Environment.TickCount64+durationMs;
                started=true;
            }else panel.Hide();
            Record(focused?"visible":"focus-lost");
        };
        timer.Start();
        Application.Run(context);
    }
}
