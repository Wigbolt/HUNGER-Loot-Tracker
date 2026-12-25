// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Text;

partial class Loot {
    // Record counters for every price read. Format only on the existing writer.
    readonly record struct PriceRow(long Qpc,double Ms,int Slots,int Items,int Changed,int Same,
        int Added,int Removed,int Covered,int Hits,int Misses,bool Full,bool Partial,bool Show,
        bool Hide,bool Move,bool Resize);
    readonly PriceRow[] priceRows=new PriceRow[128];
    int rowCount;
    void SavePriceRow(PriceRow row){
        priceRows[rowCount++]=row;
        if(rowCount==priceRows.Length)FlushRows();
    }
    void FlushRows(){
        if(rowCount==0)return;
        var rows=priceRows.AsSpan(0,rowCount).ToArray();
        rowCount=0;
        hubPerf.Enqueue(()=>{
            const string header="qpc,ms,visibleSlots,recognizedSlots,changedSlots,unchangedSlots,newSlots,removedSlots,occludedSlots,priceCacheHits,priceCacheMisses,fullRepaint,partialRepaint,windowShown,windowHidden,windowMoved,windowResized";
            var file=Path.Combine(sessionDir.Value,HubPerformance.TraceName("price-samples"));
            var output=new StringBuilder(16000);
            bool reset=!File.Exists(file) || new FileInfo(file).Length>=512*1024;
            if(reset)output.AppendLine(header);
            foreach(var r in rows)output.AppendLine(FormattableString.Invariant($"{r.Qpc},{r.Ms:F4},{r.Slots},{r.Items},{r.Changed},{r.Same},{r.Added},{r.Removed},{r.Covered},{r.Hits},{r.Misses},{r.Full},{r.Partial},{r.Show},{r.Hide},{r.Move},{r.Resize}"));
            if(reset)File.WriteAllText(file,output.ToString());
            else File.AppendAllText(file,output.ToString());
        });
    }
}
