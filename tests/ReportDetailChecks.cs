// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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
                protectedLoot=938,cachedSplit=true,cause="Waif",party=1,map="Sarlat Farm" };
            System.IO.Directory.CreateDirectory(app.reportFolder);
            app.SaveDetails(saved);
            var restored=Expedition.Parse(saved.Record());
            app.ReadDetails(restored);
            if(!restored.cachedSplit || restored.protectedLoot!=938 || restored.cause!="Waif")
                throw new Exception("Estimated split or Waif missing from report");
            saved.cause="Suicide";
            app.SaveDetails(saved);
            app.ReadDetails(restored);
            if(restored.cause!="Suicide")throw new Exception("Suicide missing after reopening report");
        }
        using(var tile=new Bitmap(318,24))
            if(ReadParty(tile)!=0) throw new Exception("Invented party size");
        using(var panel=new Bitmap(318,24)) {
            Action<byte[],int,int,int> paint=delegate(byte[] mask,int left,int width,int step) {
                for(int i=0;i<mask.Length*8;i++)
                    if((mask[i>>3]&(1<<(i&7)))!=0)
                        panel.SetPixel(left+(i%width)*step,(i/width)*step,Color.White);
            };
            paint(duoMask,292,26,1);
            if(ReadParty(panel)!=0) throw new Exception("Group size without result anchors");
            paint(partyMask,0,106,2);
            paint(partyIcon,260,15,2);
            if(ReadParty(panel)!=2) throw new Exception("Duo reference not recognized");
            // A resized 4:3 result retains the compact lettering of the 16:10 source.
            panel.Tag=new Size(1600,1200);
            using(var g=Graphics.FromImage(panel))g.Clear(Color.Black);
            paint(party1050,0,106,2);
            paint(tallPartyIcon,268,15,2);
            if(ReadParty(panel)!=0) throw new Exception("Party without a visible number");
            paint(solo1050,292,26,1);
            if(ReadParty(panel)!=1) throw new Exception("Resized Solo reference missed");
            using(var g=Graphics.FromImage(panel))g.FillRectangle(Brushes.Black,0,0,212,24);
            if(ReadParty(panel)!=0) throw new Exception("Solo without its label");
        }
        using(var tile=new Bitmap(240,64))
            if(ReadDeathCause(tile)!=null) throw new Exception("Invented cause");
        Console.WriteLine("PASS observed lockbox split, ambiguous transfer and absent metadata");
    }
}
