// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Loot {
    // Observe the state at paint time so multiple writes in one scan become one change.
    sealed class StatusSlide {
        const int Duration=410;
        readonly Timer timer=new(){Interval=16};
        readonly Form window;
        Rectangle repaint;
        long started;
        string current;
        public string Previous {get;private set;}
        public bool Running=>timer.Enabled;

        public StatusSlide(Form owner){
            window=owner;
            timer.Tick+=delegate {
                if(!CanDraw){Reset();return;}
                if(Environment.TickCount64-started>=Duration)Stop();
                owner.Invalidate(repaint);
            };
            owner.VisibleChanged+=delegate {Reset();};
            owner.Disposed+=delegate {timer.Dispose();};
        }
        bool CanDraw=>window.Visible && !window.IsDisposed && window.WindowState!=FormWindowState.Minimized;
        void Stop(){timer.Stop();Previous=null;}
        public void Reset(){Stop();current=null;}

        public bool Observe(string text,Rectangle region){
            repaint=region;
            if(!CanDraw){Reset();return false;}
            long now=Environment.TickCount64;
            if(current!=text){
                if(current!=null){
                    // Interrupt from the more visible line, never queue superseded messages.
                    if(!Running || now-started>=100)Previous=current;
                    if(Previous!=text){
                        started=now;
                        timer.Start();
                    }else Stop();
                }else Stop();
                current=text;
            }
            if(Running && now-started>=Duration)Stop();
            return Running;
        }

        public static (int oldY,int newY) Offsets(long elapsed,int distance){
            double t=Math.Clamp(elapsed/(double)Duration,0,1);
            int incoming=(int)Math.Round(distance*Math.Pow(1-t,2.4));
            return (incoming-distance,incoming);
        }

        public (int oldY,int newY) Position(int distance)=>Offsets(Environment.TickCount64-started,distance);
        public void Draw(Graphics g,Rectangle bounds,Action<Graphics,string> line){
            var (oldY,newY)=Position(bounds.Height);
            var state=g.Save();
            g.SetClip(bounds,CombineMode.Intersect);
            g.TranslateTransform(0,oldY);
            if(oldY>-bounds.Height)line(g,Previous);
            g.TranslateTransform(0,newY-oldY);
            line(g,current);
            g.Restore(state);
        }
    }
}
