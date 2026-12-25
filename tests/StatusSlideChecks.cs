// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    static void CheckStatusSlide(){
        using(var hud=new Hud{Location=new Point(-8000,-8000),Opacity=0}){
            int sounds=0;
            Action play=()=>sounds++;
            hud.PromptAtSpawn(play);
            if(sounds!=0 || hud.Pulsing)throw new Exception("Hidden spawn cue");
            hud.message="Waiting for spawn";
            hud.Show();
            hud.PromptAtSpawn(play);
            hud.PromptAtSpawn(play);
            if(sounds!=1 || !hud.Pulsing)throw new Exception("Expected one spawn cue");
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            while(hud.Pulsing && elapsed.ElapsedMilliseconds<2500){
                Application.DoEvents();
                System.Threading.Thread.Sleep(10);
            }
            if(hud.Pulsing || !hud.Prompting)throw new Exception("Spawn pulse did not settle");
            hud.message="";
            hud.PromptAtSpawn(play);
            hud.message="";
            if(sounds!=2 || hud.Pulsing || hud.Prompting)throw new Exception("Early inventory scan");
            Console.WriteLine("PASS spawn cue, one sound, timer shutdown, early inventory and hidden HUD");
        }
        foreach(int distance in new[]{32,54,80}){
            int last=distance;
            for(int t=0;t<=420;t+=5){
                var (a,b)=StatusSlide.Offsets(t,distance);
                if(b-a!=distance || b<0 || b>last || (t==0 && a!=0) || (t>=410 && b!=0))
                    throw new Exception("Invalid slide travel");
                last=b;
            }
        }
        using var owner=new Form{StartPosition=FormStartPosition.Manual,Location=new Point(-8000,-8000),
            ShowInTaskbar=false,Opacity=0};
        var slide=new StatusSlide(owner);
        var bounds=new Rectangle(0,0,222,54);
        owner.Show();
        if(slide.Observe("Waiting for spawn",bounds) || !slide.Observe("Searching for a raid",bounds))
            throw new Exception("Initial status or queue transition");
        using var bmp=new Bitmap(222,54);
        using var g=Graphics.FromImage(bmp);
        string latest=null;
        slide.Observe("Loading Jacques Bridge",bounds);
        slide.Draw(g,bounds,(_,text)=>latest=text);
        if(latest!="Loading Jacques Bridge" || !g.Transform.IsIdentity)throw new Exception("Interrupted slide");
        slide.Reset();
        if(slide.Observe("",bounds) || slide.Observe("",bounds))throw new Exception("Counter restarted animation");
        if(!slide.Observe("Raid ended · Died",bounds))throw new Exception("Missed end");
        owner.Hide();
        if(slide.Running || slide.Previous!=null)throw new Exception("Hidden animation");
        owner.Show();
        if(slide.Observe("Raid ended · Died",bounds))throw new Exception("Stale end");
        slide.Observe("Waiting for spawn",bounds);
        var clock=System.Diagnostics.Stopwatch.StartNew();
        while(slide.Running && clock.ElapsedMilliseconds<1500){
            Application.DoEvents();
            System.Threading.Thread.Sleep(5);
        }
        if(slide.Running)throw new Exception("Idle animation timer");
        Console.WriteLine("PASS status slide motion, interruption, counter, hide and timer shutdown");
    }
}
