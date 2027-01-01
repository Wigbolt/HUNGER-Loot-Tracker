// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
partial class Loot {
    public static int ReplayQueue(){
        using var a=new Loot{preparedDisplay=new Size(2560,1440),autoStart=true,readyForBag=false};
        DateTime At(string clock)=>DateTime.ParseExact("20261219 "+clock,"yyyyMMdd HH:mm:ss.fff",null);
        var queue=At("16:44:48.619");
        a.cycle.Observe(EntrySignal.Queue,true,queue.AddMilliseconds(-160));
        a.cycle.Observe(EntrySignal.Queue,true,queue);
        a.queueWindow=(nint)(-123);
        a.queuePid=uint.MaxValue;
        a.queuedAt=Environment.TickCount64-(long)(At("16:46:47.914")-queue).TotalMilliseconds;
        Console.WriteLine("16:44:48.619 queue / 16:44:51.586 background / 16:46:47.914 invalid HWND");
        a.UpdateWatch(false);
        foreach(string t in new[]{"16:49:29.000","16:49:37.000","16:53:51.915","16:54:49.596","16:54:50.352"}){
            var now=At(t);
            a.cycle.Next(now);
            Console.WriteLine($"{t} {a.cycle.Phase} locationEligible={a.LocationDue(now)}");
            if(t=="16:49:37.000" && !a.LocationDue(now))return 1;
        }
        return 0;
    }
}
