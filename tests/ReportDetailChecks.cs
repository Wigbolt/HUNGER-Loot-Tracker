// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot
{
    static void CheckReportDetails()
    {
        var item=TestItem("Apple Pie",100,1);
        var run=new Expedition { result="Died",value=844,pouch=25 };
        run.finds.Add(new FindValue { name=item.item.name,quantity=1,value=819 });
        var reading=new Reading { lockboxVisible=true,slots={item} };
        var baseline=new Dictionary<string,int>();
        if(ProtectedValue(reading,baseline,run)!=819) throw new Exception("Lockbox gain missed");
        reading.cachedBox=true;
        reading.lockboxVisible=false;
        if(ProtectedValue(reading,baseline,run)!=819) throw new Exception("Last observed lockbox missed");
        reading.ambiguous=true;
        if(ProtectedValue(reading,baseline,run)!=null) throw new Exception("Ambiguous cached box valued");
        reading.ambiguous=reading.cachedBox=false;
        reading.lockboxVisible=true;
        reading.provisional=true;
        if(ProtectedValue(reading,baseline,run)!=null) throw new Exception("Inferred lockbox valued");
        reading.provisional=false;
        baseline[item.item.name]=1;
        if(ProtectedValue(reading,baseline,run)!=null) throw new Exception("Ambiguous lockbox gain");
        reading.slots.Clear();
        if(ProtectedValue(reading,baseline,run)!=0) throw new Exception("Empty lockbox");
        run.result="Extracted";
        if(ProtectedValue(reading,baseline,run)!=null) throw new Exception("Extraction split");
        using(var app=new Loot()) {
            var saved=new Expedition { id="Run-20261215-230751-018-9aed",result="Died",value=950,pouch=12,
                protectedLoot=938,cachedSplit=true,waif=true,party=1,map="Sarlat Farm" };
            System.IO.Directory.CreateDirectory(app.reportFolder);
            app.SaveDetails(saved);
            var restored=Expedition.Parse(saved.Record());
            app.ReadDetails(restored);
            if(!restored.cachedSplit || restored.protectedLoot!=938 || !restored.waif || restored.brute)
                throw new Exception("Estimated split or Waif missing from report");
        }
        using(var tile=new Bitmap(318,24))
            if(ReadParty(tile)!=0) throw new Exception("Invented party size");
        using(var tile=new Bitmap(220,64))
            if(ReadBrute(tile)) throw new Exception("Invented cause");
        Console.WriteLine("PASS observed lockbox split, ambiguous transfer and absent metadata");
    }
}
