// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

internal static class ReportCalculations {
    internal static int TimedSeconds(int minutes,int seconds)=>minutes>=0?minutes*60:seconds;
    internal static string Duration(int minutes,int seconds)=>minutes>=0?minutes+"m":"~"+seconds/60+":"+(seconds%60).ToString("00");
    internal static int Elapsed(TimeSpan time)=>(int)Math.Max(0,time.TotalSeconds);
    // Dashboard uses midpoint-to-even. Historical extraction cards round away from zero.
    internal static long DashboardAverage(decimal total,int count)=>(long)Math.Round(total/count);
    internal static long Gain(long current,long baseline)=>Math.Max(0,current-baseline);
    internal static long? Protected(int count,int original,int? units,long amount,long items){
        if(units is not int n)return original>=count?(long?)0:null;
        if(original>0 && n+original!=count || n<1 || amount%n!=0)return null;
        long value=amount/n*Math.Min(n,count);
        return value>=0 && value<=items?(long?)value:null;
    }

    internal struct History {
        decimal total,timedLoot,timedSeconds;
        long? best;
        bool bestPartial;
        internal int Wins,Streak,Longest,Partial;
        internal long? Average=>Wins>0?(long)Math.Round(total/Wins,MidpointRounding.AwayFromZero):null;
        internal long? PerMinute=>timedSeconds>0?(long)Math.Round(timedLoot*60/timedSeconds,MidpointRounding.AwayFromZero):null;
        internal bool Add(bool extracted,long value,bool partial,int seconds){
            if(!extracted){Streak=0;return false;}
            Wins++;Longest=Math.Max(Longest,++Streak);
            if(partial)Partial++;
            else if(seconds>0){timedLoot+=value;timedSeconds+=seconds;}
            total+=value;
            if(best==null || value>best || value==best && bestPartial && !partial){
                best=value;bestPartial=partial;return true;
            }
            return false;
        }
    }
}
