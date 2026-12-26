// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;

partial class Loot {
    readonly TraceRing focusTrace=new(HubPerformance.TraceName("focus"));
    bool backgroundActive;
    long sessionGeneration,processStamp,nextIdentityCheck,nextWatch,stoppingSince;
    int failures;
    bool? wasFocused;
    bool captureQuarantined;
    Size queueSize,queueDisplay;
    EntryPhase previousPhase;
    static long ProcessStamp(uint pid){
        try{
            using var process=Process.GetProcessById(checked((int)pid));
            return process.HasExited?-1:process.StartTime.ToUniversalTime().Ticks;
        }catch(Exception e)when(e is ArgumentException or InvalidOperationException or OverflowException){return -1;}
        catch(System.ComponentModel.Win32Exception){return 0;}
    }
    void FocusEvent(string reason,double openMs=0){
        long now=Environment.TickCount64;
        focusTrace.Add($"{DateTimeOffset.Now:O} qpc={Stopwatch.GetTimestamp()} build={BuildIdentity} sessionGeneration={sessionGeneration} foreground={wasFocused} minimized={queueWindow!=0 && IsIconic(queueWindow)} previousPhase={previousPhase} currentPhase={cycle.Phase} queueAgeMs={(queueWindow==0?0:now-queuedAt)} arrivalAgeMs={(arrival==null?0:now-arrival.Since)} backgroundTask={!watchTask.IsCompleted} backgroundCaptureActive={backgroundActive} backgroundCancellationRequested={stoppingSince!=0} dxgiOpenMs={openMs:F3} gameplayEvidence={compassHits} reason={reason}");
        previousPhase=cycle.Phase;
    }
    void StopWatchCapture(){
        if(watch==null)return;
        var owner=watch;
        watch=null;
        stoppingSince=Environment.TickCount64;
        owner.Cancel();
        FocusEvent("BACKGROUND CAPTURE STOP REQUESTED");
    }
    bool CurrentWatch(CancellationTokenSource owner,long id,nint hwnd,uint pid){
        if(watch!=owner || sessionGeneration!=id || queueWindow!=hwnd || queuePid!=pid ||
           IsDisposed || Disposing || !automatic.Checked || !AwaitingSpawn || ending || !matchAlerts)return false;
        GetWindowThreadProcessId(hwnd,out uint current);
        if(current!=pid || pid==0 || System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size!=queueDisplay)return false;
        long stamp=ProcessStamp(pid);
        return stamp>=0 && (processStamp<=0 || stamp==0 || processStamp==stamp);
    }
    nint liveWindow;
    uint livePid;
    long liveStamp;
    void CheckGameSession(){
        GetWindowThreadProcessId(gameWindow,out uint pid);
        if(pid==0)return;
        long stamp=ProcessStamp(pid);
        if(stamp<0)return;
        if(livePid!=0 && (pid!=livePid || (stamp>0 && liveStamp>0 && stamp!=liveStamp))){
            sessionGeneration++;
            generation++;
            ForgetBoxMove();
            scanner?.Invalidate();
            FocusEvent("GAME PROCESS CHANGED");
            if(queueWindow!=0 || cycle.Phase!=EntryPhase.Waiting)ResetLostSearch();
            if(start!=null && !reported && !hubPaused)PauseAtHub("Game restarted");
        }
        liveWindow=gameWindow;
        livePid=pid;
        liveStamp=stamp;
        panelWake?.Attach(gameWindow,pid);
    }
    bool QueueIdentity(bool focused,long now){
        GetWindowThreadProcessId(queueWindow,out uint current);
        if(focused){
            GetWindowThreadProcessId(gameWindow,out uint active);
            if(active!=queuePid)return false;
        }
        bool replaced=focused && gameWindow!=queueWindow;
        if(now>=nextIdentityCheck || current!=queuePid || replaced){
            var stamp=ProcessStamp(queuePid);
            if(stamp<0 || (stamp!=0 && processStamp>0 && stamp!=processStamp))return false;
            if(stamp>0)processStamp=stamp;
            nextIdentityCheck=now+1000;
        }
        var size=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size;
        if(replaced || size!=queueSize || displayDirty && watch!=null){
            StopWatchCapture();
            sessionGeneration++;
            if(replaced)queueWindow=gameWindow;
            queueDisplay=queueSize=size;
            foregroundEvidence=new();
            arrival?.InterruptHud();
            InterruptLocation();
            FocusEvent(replaced?"WINDOW RECREATED":"DISPLAY CHANGED");
        }
        if(!focused && current!=queuePid)StopWatchCapture();
        return true;
    }
}
