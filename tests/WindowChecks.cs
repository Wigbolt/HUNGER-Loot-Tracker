// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

partial class Loot
{
    static void CheckMatchEvidence()
    {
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
