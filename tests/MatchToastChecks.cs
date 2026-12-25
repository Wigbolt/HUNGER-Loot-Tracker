// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

partial class Loot
{
    static void CheckMatchToast()
    {
        int calls=0;
        using var crest=System.IO.File.Exists("Tracker.ico")?new Icon("Tracker.ico",48,48):new Icon(SystemIcons.Application,48,48);
        MatchToast Sample(bool success=true)=>new("Match found","Your expedition is launching.",crest,
            ()=>{ calls++; return success; });
        void ClickAt(MatchToast t,Point from,Point to,MouseButtons button=MouseButtons.Left)
        {
            void Send(string name,Point p)=>typeof(MatchToast).GetMethod(name,
                BindingFlags.Instance|BindingFlags.NonPublic).Invoke(t,new object[]{new MouseEventArgs(button,1,p.X,p.Y,0)});
            Send("OnMouseDown",from);
            Send("OnMouseUp",to);
        }
        Point cross=new(384,25),body=new(100,50),action=new(100,124);
        using(var t=Sample()) {
            t.Location=new Point(-20000,-20000);
            var before=GetForegroundWindow();
            t.Show();
            if(GetForegroundWindow()==t.Handle && before!=t.Handle)throw new Exception("Toast stole focus");
            using var image=new Bitmap(t.Width,t.Height);
            t.DrawToBitmap(image,t.ClientRectangle);
            if(Environment.GetEnvironmentVariable("LOOT_TOAST_PREVIEW") is string file)image.Save(file,System.Drawing.Imaging.ImageFormat.Png);
            if(ReturnToGame(t.Handle,(uint)Environment.ProcessId) || ReturnToGame(t.Handle,1) || ReturnToGame(0,0))
                throw new Exception("Invalid target accepted");
            ClickAt(t,cross,body);
            ClickAt(t,body,body,MouseButtons.Right);
            ClickAt(t,cross,cross);
            if(calls!=0 || !t.IsDisposed)throw new Exception("Dismissal triggered game switch");
        }
        using(var t=Sample())ClickAt(t,body,body);
        using(var t=Sample())ClickAt(t,action,action);
        using(var t=Sample(false)) {
            ClickAt(t,action,action);
            if(calls!=3 || t.IsDisposed)throw new Exception("Toast action or fallback failed");
        }
        Console.WriteLine("PASS match notification, close, click, stale window and fallback");
    }
}
