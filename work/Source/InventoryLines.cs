// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Owned by the UI thread after validation. The grid is a view, not scan storage.
    sealed class ItemLine(string slot,string name,string quantity,string price,bool key) {
        public readonly string Slot=slot;
        public readonly bool Key=key;
        public string Name=name,Quantity=quantity,Price=price,Value;
        public Color Ink,ValueInk;
        public bool TryValue(out int count,out int unit,out long value){
            bool ok=InventoryValuation.TryLine(Name,Quantity,Price,out count,out unit,out value);
            Ink=ok?Color.WhiteSmoke:Color.Gold;
            ValueInk=Name==KeyLabel?Color.Wheat:Color.WhiteSmoke;
            Value=ok?(Name==KeyLabel?"~ ":"")+FormatMoney(value):"Check";
            return ok;
        }
    }
    readonly List<ItemLine> lines=new(48);
    bool rebuildGrid;
    // A screenshot opened mid-raid shares the editor, never the live reading or its caches.
    Reading filePreview;
    void CalculatePreview(){
        bool ok=InventoryValuation.TryPouch(money[0].Text,money[1].Text,money[2].Text,out long sum);
        foreach(var row in lines){
            if(row.TryValue(out _,out _,out long value))sum+=value;
            else ok=false;
        }
        PresentLines();
        totals.Text="Screenshot   "+FormatMoney(sum)+(ok?"":"  ~");
        status.Text="Preview only. This image does not change your current raid.";
    }
    void PrepareLines(Reading data){
        lines.Clear();
        foreach(var e in data.AllItems()){
            string slot=data.equipped.Contains(e)?GearLabel(e.slot)+(e.bounds.IsEmpty?"*":"")
                :e.slot==100?(data.provisional?"L?":data.cachedBox?"L*":"L")
                :e.slot>100?(data.cachedSling?"S*":"S")+(e.slot-100):e.slot.ToString();
            lines.Add(new(slot,e.item?.name??"Unknown",e.count<0?"?":e.count.ToString(),
                // Raid coins normally settle in the pouch. Keep a possible slot match unresolved
                // until explicitly corrected, so it cannot also inflate the reported pouch gain.
                e.item==null || e.item.CoinValue!=0 || e.item.UnitPrice<0?"?":e.item.UnitPrice.ToString(),e.item?.name==KeyLabel));
        }
        rebuildGrid=true;
    }
    void PresentLines(){
        if(!table.Visible || table.IsDisposed)return;
        bool prior=busy;
        busy=true;
        try{
            if(rebuildGrid)table.Rows.Clear();
            for(int i=0;i<lines.Count;i++){
                var line=lines[i];
                if(rebuildGrid){
                    table.Rows.Add(line.Slot,line.Name,line.Quantity,line.Price,line.Value);
                    if(line.Key){
                        var cell=new DataGridViewComboBoxCell { FlatStyle=FlatStyle.Flat };
                        cell.Items.Add(KeyLabel);
                        foreach(var p in products)if(EpicKeys.Contains(p.name))cell.Items.Add(p.name);
                        table.Rows[i].Cells[1]=cell;
                        cell.Value=line.Name;
                        cell.ToolTipText="Average of three epic keys. Choose the exact key to override this scan.";
                    }
                }
                var row=table.Rows[i];
                if(!rebuildGrid && !Equals(row.Cells[4].Value,line.Value))row.Cells[4].Value=line.Value;
                if(row.DefaultCellStyle.ForeColor!=line.Ink)row.DefaultCellStyle.ForeColor=line.Ink;
                if(row.Cells[4].Style.ForeColor!=line.ValueInk)row.Cells[4].Style.ForeColor=line.ValueInk;
            }
            rebuildGrid=false;
        }finally{busy=prior;}
    }
    void EditLine(int index,int column){
        if(busy || rebuildGrid || (uint)index>=lines.Count || column<1 || column>3)return;
        var line=lines[index];
        var cells=table.Rows[index].Cells;
        if(column==1){
            line.Name=Convert.ToString(cells[1].Value);
            var product=line.Name==KeyLabel?AverageKey():products.Find(p=>p.name==line.Name);
            busy=true;
            try{cells[3].Value=product==null?"?":product.UnitPrice.ToString();}
            finally{busy=false;}
        }
        line.Quantity=Convert.ToString(cells[2].Value);
        line.Price=Convert.ToString(cells[3].Value);
        Calculate();
    }
}
