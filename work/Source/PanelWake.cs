// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    PanelWake panelWake;

    // Notifications only advance a normal scan. They never establish panel
    // state, transfer ownership or bypass the foreground capture handoff.
    void WakeScan(bool? showing){
        if(scanning || IsDisposed || Disposing || !pulse.Enabled || recipeBook!=null)return;
        var foreground=GetForegroundWindow();
        if(showing.HasValue){
            if(wasFocused!=true || foreground!=liveWindow || !overlayEnabled || HubOnly ||
               busy || ending || !automatic.Checked || !Enabled || !hud.locked || displayDirty ||
               showing.Value==(inventoryOpen || inContainer))return;
        }else if(wasFocused==(foreground==liveWindow))return;
        panelWake.Started++;
        ScanTick(showing==true?"show":showing==false?"hide":"focus",panelWake.SignalAt);
    }

    sealed partial class PanelWake : IDisposable {
        const uint Foreground=3,Show=0x8002,Hide=0x8003;
        const int CursorObject=-9;
        delegate void EventProc(nint hook,uint kind,nint window,int obj,int child,uint thread,uint time);
        [DllImport("user32.dll")]
        static extern nint SetWinEventHook(uint first,uint last,nint module,EventProc notify,uint pid,uint thread,uint flags);
        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(nint hook);

        readonly EventProc notify;
        readonly Action<bool?> scan;
        readonly Timer timer=new();
        nint focusHook,cursorHook,game;
        uint owner;
        bool? pending;
        bool focused,disposed;
        long lastCursor;
        public long SignalAt { get; private set; }
        int shows,hides,focusChanges,fired;
        public int Started;
        public string Summary()=>$"wake cumulative cursorHook={cursorHook!=0} focusHook={focusHook!=0} shows={shows} hides={hides} focus={focusChanges} fired={fired} started={Started}";
        public PanelWake(Action<bool?> scan){
            this.scan=scan;
            notify=Receive;
            timer.Tick+=Fire;
        }

        // Out-of-context delivery to this UI thread. Listen for object
        // visibility only in the known game process, never across the desktop.
        public void Attach(nint window,uint pid){
            if(disposed || pid==0 || window==0)return;
            Cancel();
            if(owner==pid && game==window && cursorHook!=0 && focusHook!=0){focused=true;return;}
            owner=pid;
            game=window;
            if(cursorHook!=0)UnhookWinEvent(cursorHook);
            cursorHook=SetWinEventHook(Show,Hide,0,notify,pid,0,0);
            if(focusHook==0)focusHook=SetWinEventHook(Foreground,Foreground,0,notify,0,0,0);
            focused=true;
        }
        void Receive(nint hook,uint kind,nint window,int obj,int child,uint thread,uint time){
            if(disposed || hook==0)return;
            if(hook==focusHook && kind==Foreground){
                bool next=window==game;
                if(focused==next)return;
                focused=next;
                focusChanges++;
                Request(null);
            }else if(hook==cursorHook && obj==CursorObject && focused){
                if(kind==Show)shows++;else hides++;
                Request(kind==Show);
            }
        }
        void Request(bool? showing){
            if(disposed || (timer.Enabled && pending==null))return;
            if(showing.HasValue){
                if(timer.Enabled){
                    if(pending!=showing)SignalAt=System.Diagnostics.Stopwatch.GetTimestamp();
                    pending=showing;return;
                }
                if(Environment.TickCount64-lastCursor<75)return;
            }
            pending=showing;
            SignalAt=System.Diagnostics.Stopwatch.GetTimestamp();
            timer.Interval=showing==true?25:1;
            timer.Start();
        }
        public void Cancel()=>timer.Stop();
        void Fire(object sender,EventArgs args){
            timer.Stop();
            if(disposed)return;
            if(pending.HasValue)lastCursor=Environment.TickCount64;
            fired++;
            scan(pending);
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            timer.Dispose();
            if(cursorHook!=0)UnhookWinEvent(cursorHook);
            if(focusHook!=0)UnhookWinEvent(focusHook);
        }
    }
}
