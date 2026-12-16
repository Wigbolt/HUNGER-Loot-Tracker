// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;

partial class Loot
{
    static void CheckDashboardStats()
    {
        var journal=new List<Expedition>();
        var empty=Summarize(journal);
        if(empty.average!=null || empty.best!=null || empty.fastest!=null ||
            empty.maps.Count!=0 || LatestSession(journal).Count!=0)throw new Exception("Empty dashboard");
        static Expedition Run(string stamp,long value,int seconds,int party,string map)=>new(){
            id="Run-"+stamp+"-000-a123",result="Extracted",value=value,seconds=seconds,party=party,map=map
        };
        var win=Run("20261216-180000",200,80,2,Farm);
        win.minutes=1;
        var death=Run("20261216-173000",5000,300,3,Bridge);
        death.result="Died";
        var partial=Run("20261216-155000",200,600,0,Forest);
        partial.partial=true;
        var earlier=Run("20261216-140959",0,600,1,null);
        journal.AddRange(new[]{win,death,partial,earlier});
        var session=LatestSession(journal);
        if(session.Count!=3 || session[0]!=win || session[2]!=partial || journal.Count!=4)
            throw new Exception("Session idle gap boundary");
        var past=LatestSession(journal,session.Count);
        if(past.Count!=1 || past[0]!=earlier)throw new Exception("Past session paging");
        using(var view=new Loot()){
            view.journal.Clear();
            view.journal.AddRange(journal);
            view.RefreshStats();
            foreach(var size in new[]{new System.Drawing.Size(826,572),new System.Drawing.Size(1060,740)}){
                view.ClientSize=size;
                using var frame=new System.Drawing.Bitmap(size.Width,size.Height);
                using var g=System.Drawing.Graphics.FromImage(frame);
                for(int tab=0;tab<3;tab++){
                    view.SelectPage(tab);
                    view.PaintHome(g);
                    var cached=view.dashboard;
                    view.PaintHome(g);
                    if(cached==null || cached!=view.dashboard || cached.Size!=size)
                        throw new Exception("Dashboard repaint invalidation");
                }
            }
            view.SelectPage(1);
            using var card=view.SessionCard();
            if(card.Width!=1080 || card.Height!=560 || view.Runs.Count!=3)
                throw new Exception("Session card");
            view.journal.Clear();
            view.RefreshStats();
            if(view.dashboard!=null || view.Runs.Count!=0)throw new Exception("Stale session");
        }
        var s=Summarize(journal);
        if(s.count!=4 || s.wins!=3 || s.longest!=2 || s.streak!=1 || s.total!=400 ||
           s.average!=133 || s.partial!=1 || s.best!=win || s.fastest!=win ||
           s.seconds!=1560 || s.perMinute!=18 || journal[0]!=win)
            throw new Exception("Dashboard records or earnings");
        if(s.maps.Count!=4 || s.groups.Count!=4 || s.groups[0].name!="Solo" ||
            s.groups[1].total!=200 || s.groups[2].wins!=0 || s.groups[3].name!="Unknown" ||
            s.maps.Find(g=>g.name==Bridge).total!=0 || s.maps[0].total!=200)
            throw new Exception("Dashboard breakdown");
        var loss=Summarize(new(){death});
        if(loss.average!=null || loss.total!=0 || loss.best!=null || loss.fastest!=null ||
            loss.seconds!=300)throw new Exception("Death is not extraction income");
        win.id="Run-20261217-000001";
        death.id="Run-20261216-235950";
        if(LatestSession(journal).Count!=1)throw new Exception("Midnight boundary");
        win.id="Run-a123";
        if(LatestSession(journal).Count!=1)throw new Exception("Missing start date");
        Console.WriteLine("PASS dashboard records, groups, extraction income and session boundaries");
    }
}
