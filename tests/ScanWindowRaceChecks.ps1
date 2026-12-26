# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Run with pwsh in a fresh process. Compile only the two resumption guards against
# synthetic inputs. No application, window, native API, capture or recording.
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot '../work/Source'
$loot=Get-Content "$source/Loot.cs" -Raw
function Get-ResumeGuard($method){
    $pattern='(?s)await scanner\.'+$method+'\([^;]*\);(?:(?!await scanner\.).)*?\n(?<pad> +)(?<guard>if\(IsDisposed \|\| Disposing\)return;.*?\n\k<pad>\})'
    $body=[regex]::Match($loot,$pattern).Groups['guard'].Value
    if(!$body.Contains('RecheckScanWindow();') -or !$body.Contains('scanner.Invalidate(')){throw "Check $method adapter"}
    return $body
}
$wide=Get-ResumeGuard 'ReadWide'
$panel=Get-ResumeGuard 'Read'
$fit=[regex]::Match($loot,'(?ms)^    static bool GameFits\(.*?^    }').Value
$layout=[regex]::Match((Get-Content "$source/DisplayChecks.cs" -Raw),'(?s)bool LayoutChanged\([^;]+;').Value
$recheck=[regex]::Match((Get-Content "$source/ScanWindow.cs" -Raw),'(?ms)^    void RecheckScanWindow\(.*?^    }').Value
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Threading.Tasks;
public class ScanWindowRace {
    $fit
    $layout
    $recheck
    static Rectangle client;
    struct NativeRect { public int right,bottom; }
    static bool GetClientRect(nint w,out NativeRect r){r=new(){right=client.Width,bottom=client.Height};return w!=0;}
    static bool ClientToScreen(nint w,ref Point p){p=client.Location;return w!=0;}
    sealed class Screen {public static Screen PrimaryScreen; public Rectangle Bounds;}
    nint gameWindow=1,preparedWindow=1,focus=1;
    nint GetForegroundWindow()=>focus;
    uint monitorDpi=96,preparedDpi=96;
    Size preparedDisplay,initialWaitDisplay;
    long nextDisplayCheck=100;
    bool displayDirty,inventoryOpen,accepted,discarded,closed,shown=true;
    string candidate="first";
    int generation=7,lastLayout=1;
    bool IsDisposed=false,Disposing=false,busy=false,ending=false,reported=false,Enabled=true,overlayEnabled=true;
    object data=new(),recipeBook=null,currentPanelMeter=new();
    readonly (bool locked,(int mode,int _) style) hud=(true,(1,0));
    readonly (bool Checked,int _) automatic=(true,0),captureIssues=(false,0);
    ScanWindowRace scanner=>this;
    ScanWindowRace panelMeter=>this;
    ScanWindowRace hover=>this;
    void Clear(){}
    void ClearTrader(){}
    void SyncOverlay(bool focused){if(!focused)shown=false;}
    void DismissPrices()=>shown=false;
    void Closed(){}
    void Invalidate(bool close){discarded=true;closed=close;}

    async Task Resume(bool widePath,Task pending){
        var target=gameWindow;
        var display=preparedDisplay;
        int epoch=generation,version=generation,modeAtRead=hud.style.mode;
        bool full=inventoryOpen=!widePath,diagnostics=captureIssues.Checked,overlayAtRead=overlayEnabled;
        object before=data,ready=new();
        await pending;
        if(widePath){
            $wide
        }else{
            $panel
        }
        accepted=true;
    }

    public static void Check(){
        int stale=0,checks=0,fresh=0,returns=0;
        foreach(var size in new Size[]{new(1920,1080),new(1680,1050),new(2304,1440),new(2560,720),new(5120,1440)})
        foreach(bool widePath in new[]{true,false})
        foreach(string change in new[]{"valid","focus","epoch","epoch+focus","DPI","scale","other monitor","mode","no display"}){
            var a=new ScanWindowRace{preparedDisplay=size,initialWaitDisplay=size};
            Screen.PrimaryScreen=new(){Bounds=client=new(Point.Empty,size)};
            var pending=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var result=a.Resume(widePath,pending.Task);
            switch(change){
                case "focus":a.focus=2;break;
                case "epoch":a.generation++;break;
                case "epoch+focus":a.generation++;a.focus=2;break;
                case "DPI":a.monitorDpi=144;break;
                case "scale":Screen.PrimaryScreen.Bounds=client=new(0,0,2560,1440);break;
                case "other monitor":client.X=-size.Width;break;
                case "mode":a.displayDirty=true;break;
                case "no display":Screen.PrimaryScreen=null;break;
            }
            pending.SetResult(true);
            result.GetAwaiter().GetResult();
            string label=size+" "+(widePath?"ReadWide":"Read")+" "+change;
            if(a.accepted!=(change=="valid")||a.discarded==a.accepted)throw new Exception("Wrong decision "+label);
            if(a.accepted&&(!a.shown||a.candidate!="first"))throw new Exception("Valid state lost "+label);
            if(!widePath&&a.discarded&&(a.lastLayout!=0||a.currentPanelMeter!=null))throw new Exception("Panel state "+label);
            if(change is "DPI" or "scale" or "other monitor" or "mode" or "no display")
                if(!a.displayDirty||!a.closed||a.shown||a.candidate!=""||a.nextDisplayCheck!=0||!a.initialWaitDisplay.IsEmpty)
                    throw new Exception("Geometry not invalidated "+label);
            if(change=="epoch"){
                a.discarded=false;
                a.Resume(widePath,Task.CompletedTask).GetAwaiter().GetResult();
                if(!a.accepted||a.discarded)throw new Exception("Fresh generation rejected "+label);
                fresh++;
            }
            if(a.focus!=1&&(a.shown||a.candidate!="")){
                Console.WriteLine("STALE "+label+" prices="+a.shown+" candidate="+a.candidate);
                stale++;
            }
            if(change=="focus"){
                // Restore focus with the same window, then move it one pixel.
                // A return to the old bounds alone must not clear a dirty layout.
                a.focus=1;
                void Retry(bool valid){
                    a.accepted=a.discarded=false;
                    a.Resume(widePath,Task.CompletedTask).GetAwaiter().GetResult();
                    if(a.accepted!=valid||a.discarded==valid||a.displayDirty==valid||a.shown||a.candidate!="")
                        throw new Exception("Stale state after refocus "+label+" "+client);
                }
                Retry(true);
                if(widePath)client.X++;else client.Y--;
                Retry(false);
                client=Screen.PrimaryScreen.Bounds;
                Retry(false);
                returns++;
            }
            checks++;
        }
        Console.WriteLine("Resume decisions checked="+checks+" fresh generation="+fresh+" stale on focus loss="+stale);
        if(stale!=0)throw new Exception("Lost focus must clear prices and pending confirmation before return");
        Console.WriteLine("PASS focus return, one-pixel displacement and blocked reuse="+returns);
    }
}
"@
[ScanWindowRace]::Check()
