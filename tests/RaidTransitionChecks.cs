// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Windows.Forms;

partial class Loot
{
    internal static void CheckRaidTransitions()
    {
        // V12 and V25 have a HUD and inventory at the same sample. ProbeArrival
        // supplies a default signal while inventory is open. Use synthetic probe
        // times so the gap alone cannot invalidate the pair.
        var hud=new Arrival(ArrivalKind.RaidHud);
        var entry=new ArrivalEvidence(0);
        if(entry.Confirm(hud,0) || entry.Confirm(default,180) || entry.Confirm(hud,360) ||
           !entry.Confirm(hud,540) || entry.Map!=null)
            throw new Exception("HUD confirmation crossed an open inventory");

        // A map change must restart the pair. A subsequent miss must not erase
        // the confirmed map. Times for the matching pair follow V26's 1 Hz bins.
        var bridge=new Arrival(ArrivalKind.Spawn,Bridge);
        entry=new ArrivalEvidence(0);
        if(entry.Confirm(new Arrival(ArrivalKind.Spawn,Farm),49500) ||
           entry.Confirm(bridge,50500) || !entry.Confirm(bridge,51500) ||
           entry.Confirm(default,52500) || entry.Map!=Bridge)
            throw new Exception("Mismatched or interrupted spawn evidence");

        // A row of sampled end flags at 1 Hz cannot prove live confirmation.
        var end=new ResultSequence();
        var loss=DialogResult.No;
        var t=DateTime.UnixEpoch;
        for(int i=0;i<5;i++)
            if(end.Observe(loss,t.AddSeconds(i)))
                throw new Exception("Sparse death samples confirmed an outcome");

        // Synthetic 135 ms probes. A panel reset must also discard party/map
        // evidence, while a later failed XP screen must not prompt a second loss.
        end.Clear();
        bool Observe(int ms,int party=0,string map=null)=>end.Observe(loss,t.AddMilliseconds(ms),party,map);
        if(Observe(5000,2,Farm) || Observe(5135,2,Farm))
            throw new Exception("Premature outcome");
        end.Clear();
        if(Observe(5270) || end.Party!=0 || end.Map!=null || Observe(5405,1,Bridge) ||
           !Observe(5540,1,Bridge) || end.Party!=1 || end.Map!=Bridge)
            throw new Exception("Outcome evidence leaked across a panel reset");
        end.Clear();
        if(Observe(5675) || Observe(5810) || Observe(5945))
            throw new Exception("Duplicate loss after the XP banner");
    }
}
