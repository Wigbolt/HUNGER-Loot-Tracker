// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // All five buttons use one non-activating HWND. The native region and hit
    // tests use the same local rectangles, including the reset-only layout.
    sealed class ActionButtonView {
        public bool eye,move,active,shown;
        public string Text,AccessibleName;
        public Cursor Cursor=Cursors.Hand;
        public Size Size=new(108,30);
        public int Width { get=>Size.Width;set=>Size.Width=value; }
        public Point Location;
        public Rectangle Bounds=>new(Location,Size);
        public ActionHost Host;
        public bool Visible=>shown && Host.Visible;
        public bool Capture {get=>Host.Capture;set=>Host.Capture=value;}
        public Point PointToScreen(Point p)=>Host.PointToScreen(p+new Size(Location));
        public MouseEventHandler MouseDown,MouseUp,MouseMove,MouseClick;
        public EventHandler MouseCaptureChanged;
        public void Invalidate(){if(Visible)Host.Invalidate(Bounds);}
        public void Arrange(string label,int x,int y,bool visible){
            if(Text==label && Location==new Point(x,y) && visible==shown)return;
            Invalidate();
            Text=label;Location=new Point(x,y);shown=visible;
            Invalidate();
        }
    }

    sealed partial class ActionHost : RaidAction {
        ActionButtonView[] buttons;
        ActionButtonView hot,pressed;
        public Action<string> TracePaint;
        bool first=true;
        public void Attach(params ActionButtonView[] buttons){
            this.buttons=buttons;
            foreach(var button in buttons)button.Host=this;
        }
        public ActionButtonView Hit(Point at){
            foreach(var b in buttons)if(b.Visible && b.Bounds.Contains(at))return b;
            return null;
        }
        void HoverAt(ActionButtonView next){
            if(hot==next)return;
            hot?.Invalidate();hot=next;hot?.Invalidate();
            Cursor=next?.Cursor??Cursors.Default;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            HoverAt(Hit(e.Location));
            pressed?.MouseMove?.Invoke(pressed,e);
        }
        protected override void OnMouseLeave(EventArgs e){
            base.OnMouseLeave(e);HoverAt(null);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            pressed=Hit(e.Location);
            pressed?.MouseDown?.Invoke(pressed,e);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left){base.OnMouseUp(e);return;}
            var b=pressed;
            pressed=null;
            base.OnMouseUp(e);
            b?.MouseUp?.Invoke(b,e);
            if(b!=null && b==Hit(e.Location))b.MouseClick?.Invoke(b,e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            base.OnMouseCaptureChanged(e);
            if(!Capture)CancelPress();
        }
        public void CancelPress(){
            var b=pressed;
            pressed=null;
            b?.MouseCaptureChanged?.Invoke(b,EventArgs.Empty);
            HoverAt(null);
        }
        protected override void OnVisibleChanged(EventArgs e){
            if(!Visible){CancelPress();if(Capture)Capture=false;}
            base.OnVisibleChanged(e);
        }
        protected override void OnPaint(PaintEventArgs e){
            long begin=first?System.Diagnostics.Stopwatch.GetTimestamp():0;
            foreach(var b in buttons){
                if(!b.shown || !b.Bounds.IntersectsWith(e.ClipRectangle))continue;
                var state=e.Graphics.Save();
                e.Graphics.TranslateTransform(b.Location.X,b.Location.Y);
                var rect=new Rectangle(Point.Empty,b.Size);
                e.Graphics.SetClip(rect,System.Drawing.Drawing2D.CombineMode.Intersect);
                if(b.eye || b.move)PaintHudControl(e.Graphics,rect,b.active,b==hot,b.move);
                else PaintAction(e.Graphics,rect,b.Text,b==hot);
                e.Graphics.Restore(state);
            }
            if(first){
                first=false;
                TracePaint?.Invoke(FormattableString.Invariant($"actionPaintQpc={begin} firstPaintMs={System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds:F4}"));
            }
        }
        protected override AccessibleObject CreateAccessibilityInstance()=>new HostAccess(this);
        sealed class HostAccess(ActionHost host):ControlAccessibleObject(host){
            public override int GetChildCount()=>host.Visible?Array.FindAll(host.buttons,b=>b.shown).Length:0;
            public override AccessibleObject GetChild(int index){
                if(host.Visible)foreach(var b in host.buttons)
                    if(b.shown && index--==0)return new ButtonAccess(b);
                return null;
            }
        }
        sealed class ButtonAccess(ActionButtonView button):AccessibleObject{
            public override string Name=>button.AccessibleName??button.Text;
            public override AccessibleRole Role=>AccessibleRole.PushButton;
            public override Rectangle Bounds=>new(button.PointToScreen(Point.Empty),button.Size);
            public override AccessibleObject Parent=>button.Host.AccessibilityObject;
            public override AccessibleStates State=>button.Visible?AccessibleStates.None:AccessibleStates.Invisible;
        }
    }
}
