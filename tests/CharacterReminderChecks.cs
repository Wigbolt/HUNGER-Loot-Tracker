// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

partial class Loot {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]
    static extern int ReminderWindowStyle(nint window,int index);

    public static void CheckCharacterReminder(string previewPath){
        Init();
        if(!IsReminderGameProcess("Hunger-Win64-Shipping") || !IsReminderGameProcess("HUNGER") ||
           IsReminderGameProcess("HungerBuddy") || IsReminderGameProcess("Hunger-Win64-Shipping-Test") ||
           IsReminderGameProcess(null))throw new Exception("Reminder process whitelist");

        var previous=characters;
        var fixture=Directory.CreateTempSubdirectory("buddy-reminder-");
        try {
            characters=CharacterProfiles.Load(fixture.FullName);
            using var view=new PreviewLauncher{Opacity=0,ShowInTaskbar=false};
            // Supply offscreen bounds so the test never needs a game window or screen capture.
            Rectangle area=default;
            int polls=0;
            view.StartCharacterReminder(()=>{polls++;return area;});
            if(view.characterReminder!=null || view.pulse.Enabled || view.logFile!=null || polls!=1)
                throw new Exception("Reminder startup must wait for game focus without tracking");

            void WaitFor(Func<bool> ready){
                var until=Stopwatch.StartNew();
                while(!ready() && until.ElapsedMilliseconds<2000){
                    Application.DoEvents();
                    Thread.Sleep(10);
                }
                if(!ready())throw new Exception("Reminder visibility did not follow foreground changes");
            }

            area=new Rectangle(-20000,-20000,1280,720);
            WaitFor(()=>view.characterReminder?.Visible==true);
            var overlay=view.characterReminder;
            if(!area.Contains(overlay.Bounds) || overlay.Right!=area.Right-18 || overlay.Top!=area.Top+18)
                throw new Exception("Reminder must fit at the upper-right of the game client");
            const int passive=0x080800A0; // WS_EX_NOACTIVATE | LAYERED | TOOLWINDOW | TRANSPARENT
            if((ReminderWindowStyle(overlay.Handle,-20)&passive)!=passive ||
               AtlasTestMessage(overlay.Handle,0x84,0,0)!=(nint)(-1) ||
               AtlasTestMessage(overlay.Handle,0x21,0,0)!=(nint)3)
                throw new Exception("Reminder must pass input through without activating");
            using(var preview=new Bitmap(overlay.Width,overlay.Height)){
                overlay.DrawToBitmap(preview,overlay.ClientRectangle);
                preview.Save(previewPath);
            }

            area=Rectangle.Empty;
            WaitFor(()=>!overlay.Visible);
            area=new Rectangle(-19800,-19960,286,600);
            WaitFor(()=>overlay.Visible);
            if(overlay!=view.characterReminder || !area.Contains(overlay.Bounds) || overlay.Width!=250)
                throw new Exception("Reminder must reappear and reposition in a narrower game window");

            characters=characters.Save(characters.Add("Hugo"));
            view.CharacterChosen();
            if(!overlay.IsDisposed || view.characterReminder!=null || view.characterReminderTimer!=null)
                throw new Exception("Selecting a character must immediately remove reminder and polling");
            int after=polls;
            view.StartCharacterReminder(()=>{polls++;return area;});
            if(view.characterReminderTimer!=null || polls!=after)
                throw new Exception("Reminder must stay idle with an assigned character");

            characters=CharacterProfiles.Load(Path.Combine(fixture.FullName,"unassigned"));
            view.Show();
            view.StartCharacterReminder(()=>area);
            overlay=view.characterReminder;
            view.Close();
            if(overlay==null || !overlay.IsDisposed || view.characterReminderTimer!=null)
                throw new Exception("Closing Buddy must release the reminder and polling");
        } finally {
            characters=previous;
            fixture.Delete(true);
        }
        Console.WriteLine("PASS character reminder focus, placement, passive input, first choice and close cleanup");
    }
}