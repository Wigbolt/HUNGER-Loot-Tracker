// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    Timer characterReminderTimer;
    CharacterReminderWindow characterReminder;
    (nint window,uint pid,long expires,bool game) reminderFocus;

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(nint window);

    static bool IsReminderGameProcess(string name)=>
        string.Equals(name,"Hunger-Win64-Shipping",StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name,"Hunger",StringComparison.OrdinalIgnoreCase);

    Rectangle ReminderGameArea(){
        nint window=GetForegroundWindow();
        if(window==0 || !IsWindowVisible(window) || IsIconic(window))return Rectangle.Empty;
        GetWindowThreadProcessId(window,out uint pid);
        if(pid==0 || pid==Environment.ProcessId)return Rectangle.Empty;
        long now=Environment.TickCount64;
        if(reminderFocus.window!=window || reminderFocus.pid!=pid || now>=reminderFocus.expires){
            bool game=false;
            try {
                using var process=Process.GetProcessById((int)pid);
                game=IsReminderGameProcess(process.ProcessName);
            } catch(Exception e) when(e is ArgumentException or InvalidOperationException or Win32Exception) { }
            reminderFocus=(window,pid,now+2000,game);
        }
        var origin=Point.Empty;
        if(!reminderFocus.game || !GetClientRect(window,out var client) || !ClientToScreen(window,ref origin) ||
           GetForegroundWindow()!=window)return Rectangle.Empty;
        var area=new Rectangle(origin.X,origin.Y,client.right-client.left,client.bottom-client.top);
        return Rectangle.Intersect(area,Screen.FromRectangle(area).Bounds);
    }

    void StartCharacterReminder(Func<Rectangle> gameArea){
        if(!NeedsCharacter || characterReminderTimer!=null)return;
        characterReminderTimer=new Timer{Interval=200};
        characterReminderTimer.Tick+=(_,_)=>Refresh();
        Disposed+=DisposeCharacterReminder;
        characterReminderTimer.Start();
        Refresh();
        void Refresh(){
            if(NeedsCharacter && !Disposing && !IsDisposed)PlaceCharacterReminder(gameArea());
            else StopCharacterReminder();
        }
    }

    void PlaceCharacterReminder(Rectangle area){
        const int margin=18,height=102;
        if(area.Width<280 || area.Height<height+margin*2){
            characterReminder?.Hide();
            return;
        }
        int width=Math.Min(326,area.Width-margin*2);
        var bounds=new Rectangle(area.Right-margin-width,area.Top+margin,width,height);
        characterReminder??=new CharacterReminderWindow();
        if(characterReminder.Bounds!=bounds)characterReminder.Bounds=bounds;
        if(!characterReminder.Visible)characterReminder.Show();
    }

    void DisposeCharacterReminder(object sender,EventArgs e)=>StopCharacterReminder();
    void StopCharacterReminder(){
        Disposed-=DisposeCharacterReminder;
        characterReminderTimer?.Dispose();
        characterReminderTimer=null;
        characterReminder?.Dispose();
        characterReminder=null;
        reminderFocus=default;
    }

    sealed class CharacterReminderWindow : Form {
        const string Heading="No character selected", Status="Tracking is paused.",
            ActionFirst="Alt + Tab to HUNGER Buddy", ActionLast="and choose a character.";

        public CharacterReminderWindow(){
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;
            TopMost=true;
            DoubleBuffered=true;
            // Layering plus WS_EX_TRANSPARENT lets mouse input reach the game.
            Opacity=.98;
            Text=AccessibleName=Heading;
            AccessibleDescription=Status+" "+ActionFirst+" "+ActionLast;
        }

        protected override bool ShowWithoutActivation=>true;
        protected override CreateParams CreateParams {
            get {
                var parameters=base.CreateParams;
                const int transparent=0x20,toolWindow=0x80,noActivate=0x08000000;
                parameters.ExStyle|=transparent|toolWindow|noActivate;
                return parameters;
            }
        }
        protected override void WndProc(ref Message message){
            if(message.Msg==0x84){message.Result=(nint)(-1);return;} // HTTRANSPARENT
            if(message.Msg==0x21){message.Result=(nint)3;return;} // MA_NOACTIVATE
            base.WndProc(ref message);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(AtlasRail);
            using var rim=new Pen(Color.FromArgb(120,98,68));
            using var accent=new SolidBrush(AtlasGold);
            g.DrawRectangle(rim,0,0,Width-1,Height-1);
            g.FillRectangle(accent,1,1,3,Height-2);
            int width=Width-34;
            AtlasTitle(g,Heading,new(17,9,width,28),21);
            DashText(g,Status,new(17,37,width,18),13,AtlasSoft);
            DashText(g,ActionFirst,new(17,58,width,20),15,AtlasGold,true);
            DashText(g,ActionLast,new(17,77,width,17),14,AtlasPaper);
        }
    }
}