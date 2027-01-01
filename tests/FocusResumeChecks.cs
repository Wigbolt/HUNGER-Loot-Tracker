// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

// Build with -p:Harness=RaidChecks -p:StartupObject=FocusResume
static class FocusResume {
    [STAThread] static void Main(){
        FixtureInput.GuardBenchmark();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Environment.SetEnvironmentVariable("LOOT_BENCH","A");
        Loot.CheckResume(Screen.PrimaryScreen.Bounds.Size);
    }
}
partial class Loot {
    sealed partial class Scanner {
        public void Gap(int ms,string expected){
            var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            work.Add(()=>{
                try{
                    CheckIdle(ms);
                    string actual=wideGpu==null?"closed":wideGpu.Paused?"paused":"open";
                    if(actual!=expected || (actual!="open" && wideVersion!=-1))
                        throw new Exception($"After {ms}ms expected {expected}, got {actual}, version {wideVersion}");
                    done.SetResult();
                }catch(Exception e){done.SetException(e);}
            });
            done.Task.GetAwaiter().GetResult();
        }
    }
    sealed class PulseWindow:Form {
        protected override bool ShowWithoutActivation=>true;
    }
    public static void CheckResume(Size size){
        Init();
        // A static desktop may legitimately deliver only pointer updates.
        using var pulse=new PulseWindow{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,
            StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(0,0,2,2),TopMost=true};
        pulse.Show();
        using var hud=new Hud{Location=new Point(SystemInformation.VirtualScreen.Left-2000,0)};
        hud.message="Waiting for spawn";
        hud.Show();
        Application.DoEvents();
        hud.Refresh();
        if(hud.Commits==0)throw new Exception("No composed HUD");
        using var scanner=new Scanner();
        using var process=Process.GetCurrentProcess();
        double Read(CaptureMode mode,bool open){
            var sample=scanner.ReadWide(1,size,mode,Point.Empty,false).GetAwaiter().GetResult();
            double openMs=scanner.DeviceOpenMs;
            if(scanner.Opened!=open || sample.path is not ("panel" or "regions" or "waiting"))
                throw new Exception($"Unexpected resume {sample.path}, opened {scanner.Opened}");
            if(open && scanner.Stats.Gap!=0)throw new Exception("Stale timestamp");
            for(int i=0;sample.frame==null && i<30;i++){
                pulse.BackColor=i%2==0?Color.Black:Color.DimGray;
                pulse.Refresh();
                System.Threading.Thread.Sleep(20);
                sample=scanner.ReadWide(1,size,mode,Point.Empty,false).GetAwaiter().GetResult();
            }
            if(sample.frame==null || scanner.Maps==0)throw new Exception("No new pixels");
            return openMs;
        }
        Read(CaptureMode.Raid,true);
        scanner.Invalidate(false);
        scanner.Gap(5000,"open");
        Read(CaptureMode.Raid,false);
        scanner.Gap(20000,"paused");
        scanner.Gap(60000,"closed");
        Read(CaptureMode.Hub,true);
        scanner.Gap(20000,"closed");
        Read(CaptureMode.Raid,true);
        scanner.SuspendCapture().GetAwaiter().GetResult();
        scanner.Gap(0,"paused");
        Read(CaptureMode.Raid,true);
        scanner.SuspendCapture().GetAwaiter().GetResult();
        scanner.Gap(60000,"closed");
        Read(CaptureMode.Raid,true);
        scanner.Gap(30000,"paused");
        scanner.Invalidate();
        scanner.Gap(0,"closed");
        Read(CaptureMode.Raid,true);
        if(Environment.GetEnvironmentVariable("HB_REAL_GAPS")=="1"){
            foreach(int seconds in new[]{5,36}){
                scanner.Invalidate(false);
                System.Threading.Thread.Sleep(seconds*1000);
                scanner.Gap(0,seconds==5?"open":"paused");
                double resumed=Read(CaptureMode.Raid,seconds!=5);
                Console.WriteLine(FormattableString.Invariant($"PASS gap={seconds}s openMs={resumed:F3}"));
            }
            return;
        }
        Console.WriteLine("pair,state,private,handles,openMs,readMs");
        for(int i=0;i<34;i++){
            foreach(bool warm in i<14?new[]{i%2==0,i%2!=0}:new[]{true}){
                scanner.Invalidate(false);
                scanner.Gap(warm?30000:60000,warm?"paused":"closed");
                process.Refresh();
                var memory=process.PrivateMemorySize64;
                int handles=process.HandleCount;
                long begin=Stopwatch.GetTimestamp();
                double openMs=Read(CaptureMode.Raid,true);
                double ms=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                Console.WriteLine(FormattableString.Invariant($"{i},{(warm?"paused":"closed")},{memory},{handles},{openMs:F3},{ms:F3}"));
            }
        }
    }
}
