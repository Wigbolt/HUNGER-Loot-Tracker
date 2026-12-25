// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Loot
{
    [DllImport("user32.dll")] static extern nint WindowFromPoint(Point pt);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int w,int h,uint flags);
    sealed class TestBackdrop:Form {
        protected override bool ShowWithoutActivation=>true;
    }
    public static int CheckComposition(){
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Init();
        using(var sizing=new Hud()){
            foreach(int height in new[]{480,720,768,900,1024,1050,1080,1200,1440,1600,2160,4320}){
                sizing.FitDisplay(height);
                int px=Math.Clamp((int)Math.Round(height/72.0),18,32);
                if(sizing.Width<14*px || sizing.Height<3*px)throw new Exception("HUD status bounds "+height);
            }
        }
        foreach(int width in new[]{1920,2560,3440,5120}){
            var anchor=Hud.DefaultAnchor(new Rectangle(0,0,width,1440),new Size(280,60));
            var status=Hud.DefaultAnchor(new Rectangle(0,0,width,1440),new Size(280,60),true);
            if(status.X!=anchor.X || status.Y!=145)throw new Exception("Trader status overlap");
            if(anchor.X+280!=Math.Min(width,width/2+1280)-44 || anchor.Y!=85)
                throw new Exception("HUD default anchor "+width);
        }
        Console.WriteLine("PASS status sizing 480–4320 and ultrawide placement");
        using var back=new TestBackdrop{TopMost=false,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
            StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(320,270,430,110),BackColor=Color.FromArgb(25,41,53)};
        string saved=Environment.GetEnvironmentVariable("LOOT_COMPOSITION");
        try {
            Environment.SetEnvironmentVariable("LOOT_COMPOSITION","0");
            using var legacy=new Hud();
            if(legacy.Renderer!="legacy")throw new Exception("Renderer opt-out ignored");
        } finally {Environment.SetEnvironmentVariable("LOOT_COMPOSITION",saved);}
        using var h=new Hud{Location=new Point(332,282)};
        if(h.Renderer!="dcomp")throw new Exception("Expected default composition on "+Screen.PrimaryScreen.Bounds.Size);
        void Pump(int ms=100){
            long end=Environment.TickCount64+ms;
            do{Application.DoEvents();System.Threading.Thread.Sleep(5);}while(Environment.TickCount64<end);
            if(h.Failure!=null)throw new Exception("DComp failure "+h.Failure);
        }
        int Bright(){
            using var b=new Bitmap(h.Width,h.Height);
            using(var g=Graphics.FromImage(b))g.CopyFromScreen(h.Location,Point.Empty,h.Size);
            int count=0;
            for(int y=0;y<b.Height;y++)
                for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).G>130)count++;
            return count;
        }
        back.Show();
        back.TopMost=true;
        SetWindowPos(back.Handle,-1,0,0,0,0,0x53);
        bool clear=false;
        for(int i=0;i<8;i++){
            back.Location=new Point(16+i%4*440,16+i/4*430);
            h.Location=new Point(back.Left+12,back.Top+12);
            Pump(80);

            if(WindowFromPoint(new Point(h.Left+h.Width/2,h.Top+h.Height/2))==back.Handle &&
               Bright()==0){clear=true;break;}
        }
        if(!clear)throw new Exception("Test backdrop obscured");
        h.message="Waiting for spawn";
        h.Show();
        Pump(200);
        Console.WriteLine($"hud={h.Bounds} back={back.Bounds} visible={h.Visible} renderer={h.Renderer}");
        int draws=h.Commits,uploads=h.Uploads;
        int bright=Bright();
        Console.WriteLine($"DComp commits={draws} uploads={uploads} bright={bright}");
        if(draws!=1 || bright<40)throw new Exception("Missing status");
        for(int i=0;i<30;i++)h.Refresh();
        if(h.Commits!=draws || h.Uploads!=uploads)throw new Exception("Idle redraw");
        void CheckPassThrough(){
            var point=new Point(h.Left+h.Width/2,h.Top+h.Height/2);
            var local=WindowFromPoint(point);
            var external=System.Threading.Tasks.Task.Run(()=>WindowFromPoint(point)).Result;
            if(local!=back.Handle || external!=back.Handle)
                throw new Exception($"Hit test local={local} external={external} HUD={h.Handle} expected={back.Handle}");
        }
        CheckPassThrough();
        h.value=12345;h.message="";h.Invalidate();Pump(550);
        if(h.Commits<=draws || h.Uploads>uploads+2 || Bright()<80)throw new Exception("Slide or money");
        Console.WriteLine($"PASS idle, hit test, slide, money. commits={h.Commits} uploads={h.Uploads}");
        h.SetAlpha(0);Pump();
        if(Bright()>0)throw new Exception("Transparent capture");
        h.SetAlpha(.92);
        h.Width+=50;h.Invalidate();Pump();
        if(Bright()<80)throw new Exception("Resize");
        foreach(int px in new[]{10,19,24,32,48,19}){
            h.style=new HudStyle{counter=px,frame=px==24};
            h.FitDisplay(Screen.PrimaryScreen.Bounds.Height);
            back.Width=h.Width+40;
            h.Invalidate();Pump();
            CheckPassThrough();
            if(Bright()<30)throw new Exception("Counter size "+px);
        }
        Console.WriteLine("PASS default renderer, opt-out and counter sizes 10–48");
        h.Hide();h.Show();Pump();
        if(Bright()<80)throw new Exception("Re-show");
        h.Lock(false);Pump();
        if(WindowFromPoint(new Point(h.Left+h.Width/2,h.Top+h.Height/2))!=h.Handle)
            throw new Exception("Drag target unavailable");
        h.Lock(true);Pump();
        if(Bright()<80)throw new Exception("Re-lock");
        CheckPassThrough();
        uploads=h.Uploads;
        h.PromptAtSpawn(()=>{});Pump(180);
        if(h.Uploads!=uploads+1)throw new Exception("Spawn label uploaded per tick");
        if(!h.Pulsing || Bright()<80)throw new Exception("Spawn");
        Console.WriteLine("PASS opacity, resize, re-show, lock cycle, spawn");
        h.message="Waiting for spawn";
        h.FallBack(new InvalidOperationException("test device loss"));
        Application.DoEvents();
        h.Refresh();
        System.Threading.Thread.Sleep(120);
        if(!h.Renderer.StartsWith("legacy-fallback") || Bright()<40)throw new Exception("Legacy fallback");
        CheckPassThrough();
        Console.WriteLine("PASS fallback after simulated device loss");
        return 0;
    }
}
