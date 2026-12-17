// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

partial class Loot
{
    static void CheckMatchEvidence()
    {
        var countdown=new QueueEvidence();
        if(countdown.Confirm(QueueView.Three,0) || countdown.Confirm(QueueView.Three,480) ||
            countdown.Confirm(QueueView.Four,960) || countdown.Confirm(QueueView.Two,1440) ||
            countdown.Confirm(QueueView.One,3500) || countdown.Confirm(QueueView.Four,4000) ||
            countdown.Confirm(QueueView.Searching,4250) || countdown.Confirm(QueueView.Three,4480) ||
            !countdown.Confirm(QueueView.Two,4960))throw new Exception("Countdown sequence");
        var size=new Size(2304,1440);
        var tall=EntryArea(size,QueueArea);
        using(var tile=new Bitmap(tall.Width,tall.Height)){
            if(IsQueue(tile))throw new Exception("Blank queue band");
            foreach(int offset in new[]{0,41,80,113,160}){
                using(var g=Graphics.FromImage(tile))g.Clear(Color.Black);
                for(int i=0;i<445;i++)if((plottingTitle[i>>3]&(1<<(i%8)))!=0)
                    tile.SetPixel(16+i%89*3,offset+17+i/89*3,Color.White);
                if(!IsQueue(tile))throw new Exception("Queue missed at "+offset);
            }
        }
        if(EntryArea(new Size(1920,1080),QueueArea)!=QueueArea ||
            new RaidCycle().Next(DateTime.UtcNow)!=EntrySignal.Queue)throw new Exception("Queue polling");
        Console.WriteLine("PASS 16:10 queue band, intermediate positions and first probe");
        var q=new QueueEvidence();
        if(!q.Confirm(QueueView.Launch,0))throw new Exception("Launch must be definitive");
        var cycle=new RaidCycle();
        var now=DateTime.UtcNow;
        cycle.Found(now);
        for(int i=1;i<=110;i++)
            if(cycle.Next(now.AddSeconds(i))==EntrySignal.Queue || cycle.Searching ||
                cycle.status!="Match found")throw new Exception("Launch was lost during loading");
        if(q.Confirm(QueueView.Searching,0) || q.Confirm(QueueView.Searching,301000))
            throw new Exception("Time alone must not end a search");
        for(int i=0;i<6;i++)if(q.Confirm(QueueView.Chateau,302000+i*1000))
            throw new Exception("Transient banner loss");
        if(q.Confirm(QueueView.Unknown,308000) || q.Confirm(QueueView.Chateau,309000)
           || q.Confirm(QueueView.Chateau,319000) || q.Confirm(QueueView.Match,320000)
           || !q.Confirm(QueueView.Match,320480))throw new Exception("Match confirmation");
        for(int i=0;i<=7;i++)if(q.Confirm(QueueView.Chateau,321000+i*1000)!=(i==7))
            throw new Exception("Chateau confirmation");
        using var black=new Bitmap(1920,1080);
        if(BackgroundScene(black)!=QueueView.Unknown)throw new Exception("Blank frame");
    }

    sealed class SampleWindow : Form
    {
        protected override bool ShowWithoutActivation=>true;
        public SampleWindow(Color color) {
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            Bounds=new Rectangle(16,16,320,180);
            BackColor=color;
            ShowInTaskbar=false;
        }
    }

    public static int CheckCapture()
    {
        foreach(string path in Environment.GetCommandLineArgs()[2..]) {
            using var b=new Bitmap(path);
            Console.WriteLine(path+" "+BackgroundScene(b));
        }
        using var sample=new SampleWindow(Color.DarkSlateBlue);
        using var cover=new SampleWindow(Color.Black);
        sample.Show();
        cover.Show();
        var handle=sample.Handle;
        var size=sample.Size;
        var test=Task.Run(()=>{
            using var stream=new Duplication.WindowStream(handle,size);
            bool ok=false;
            for(int i=0;i<30 && !ok;i++) {
                System.Threading.Thread.Sleep(120);
                stream.Read(b=>{var p=b.GetPixel(160,90); ok=p.B>110 && p.R<100 && p.G<100;});
            }
            return ok;
        });
        while(!test.IsCompleted) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
        try {
            Console.WriteLine("Covered window capture = "+test.Result);
            return test.Result?0:1;
        } catch(Exception e) { Console.WriteLine(e); return 1; }
    }
}
