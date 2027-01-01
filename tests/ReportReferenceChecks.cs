// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Collections.Generic;

partial class Loot {
    static void CheckReportReference(){
        int prior=reportedFailures.Count;
        for(int i=0;i<10;i++)WarnOnce("Test fixture",new IOException());
        if(reportedFailures.Count!=prior+1)throw new Exception("Unbounded diagnostics");
        reportedFailures.Remove("Test fixture");
        foreach(long n in new[]{long.MinValue,-1L,0,1,99,100,9999,10000,long.MaxValue})
            if(FormatMoney(n)!=string.Format("{0}g {1:00}s {2:00}c",n/10000,n/100%100,n%100))
                throw new Exception("Currency rounding");
        if(ReportCalculations.DashboardAverage(5,2)!=2 || ReportCalculations.DashboardAverage(7,2)!=4 ||
           ReportCalculations.Protected(4,1,3,300,300)!=300 || ReportCalculations.Protected(4,1,3,299,300)!=null ||
           ReportCalculations.Protected(1,1,null,0,0)!=0 || ReportCalculations.Protected(1,0,null,0,0)!=null)
            throw new Exception("Dashboard or lockbox");
        var history=new List<Expedition>();
        var random=new Random(171);
        decimal sum=0,timed=0,seconds=0;
        int wins=0,partial=0,streak=0,longest=0;
        Expedition best=null,last=null;
        for(int i=0;i<200;i++){
            var r=new Expedition{id="Run-20261219-135552-469-b81e",result=i%4==0?"Died":"Extracted",
                value=random.Next(5)*101,pouch=0,partial=i%3==0,seconds=i*77,minutes=i%5==0?i:-1};
            history.Add(r);
            if(r.result=="Extracted"){
                wins++;sum+=r.value;last=r;longest=Math.Max(longest,++streak);
                if(best==null || r.value>best.value || r.value==best.value && best.partial && !r.partial)best=r;
                if(r.partial)partial++;
                else{timed+=r.value;seconds+=r.minutes>=0?r.minutes*60:r.seconds;}
            }else streak=0;
            var s=new ExtractionStats(history);
            if(s.best!=best || s.previous!=last || s.wins!=wins || s.partial!=partial ||
               s.longest!=longest || s.streak!=streak ||
               s.average!=(wins==0?(long?)null:(long)Math.Round(sum/wins,MidpointRounding.AwayFromZero)) ||
               s.perMinute!=(seconds==0?(long?)null:(long)Math.Round(timed*60/seconds,MidpointRounding.AwayFromZero)) ||
               r.Duration!=(r.minutes>=0?r.minutes+"m":"~"+r.seconds/60+":"+(r.seconds%60).ToString("00")) ||
               Expedition.Parse(r.Record()).Record()!=r.Record())throw new Exception("History "+i);
            if(i<6 && Environment.GetEnvironmentVariable("HB_CARDS") is string dir){
                if(r.result=="Died")r.protectedLoot=r.value/2;
                using var card=RunCard(r,history.GetRange(0,i));
                card.Save(Path.Combine(dir,i+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        Console.WriteLine("PASS 200 RC170 history prefixes, partial, tie, streak, durations and serialization");
    }
}
