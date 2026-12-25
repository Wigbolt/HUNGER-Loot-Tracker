// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

partial class Loot {
    static void CheckValuation(){
        if(!InventoryValuation.TryLine("A","9999","10000000",out _,out _,out long value) ||
           value!=99990000000L || !InventoryValuation.TryLine("A","1","0",out _,out _,out value) ||
           value!=0 || !InventoryValuation.TryPouch("9999","99","99",out long balance) ||
           balance!=99999999L)throw new Exception("Copper limits");
        foreach(var q in new[]{"?","0","10000","-1",""})
            if(InventoryValuation.TryLine("A",q,"1",out _,out _,out _))throw new Exception(q);
        foreach(var p in new[]{"?","-1","10000001",""})
            if(InventoryValuation.TryPrice(p,out _))throw new Exception(p);
        if(InventoryValuation.TryPouch("1","100","0",out _) ||
           InventoryValuation.TryPouch("-1","0","0",out _) ||
           InventoryValuation.TryPouch("1","0","?",out _))throw new Exception("Pouch bounds");
        for(int mask=0;mask<128;mask++){
            bool Has(int bit)=>(mask & bit)!=0;
            if(InventoryValuation.Estimated(Has(1),Has(2),Has(4),Has(8),Has(16),Has(32),Has(64))!=
               ((mask&15)!=0 || (Has(16) && (mask&96)!=96)))throw new Exception("Partial "+mask);
        }
        var previous=data;
        try{CheckValuationRows();}finally{data=previous;}
    }
    static void CheckValuationRows(){
        using var app=new Loot();
        app.CheckReading("empty valuation",true,123,0,Array.Empty<Entry>());
        void Read(long total,int missing,string note,params ItemLine[] rows){
            app.lines.Clear();
            app.lines.AddRange(rows);
            app.Calculate();
            if(app.total!=total || app.missing!=missing || app.uncertain!=(note!="") ||
               !app.valueNote.Contains(note))
                throw new Exception($"Valuation {app.total} {app.missing} {app.valueNote} expected {total} {missing} {note}");
        }
        ItemLine Row(string n,string q,string p)=>new("1",n,q,p,n==KeyLabel);
        Read(153,0,"",Row("Thin Gruel","3","10"));
        Read(153,1,"last known",Row("Thin Gruel","?","10"));
        Read(143,1,"could not be read",Row("Thin Gruel","?","10"),Row("Thin Gruel","2","10"));
        Read(123,3,"could not be read",Row("Unknown","1","1"),Row("Select key...","1","9"),Row("A","1","?"));
        Read(223,0,"average price",Row(KeyLabel,"1","100"));
        data.cachedBox=true;
        Read(123,0,"stored gear");
        app.busy=true;
        app.money[1].Text="?";
        app.busy=false;
        Read(123,1,"coin balance");
        if(app.pouchKnown)throw new Exception("Unknown pouch treated as known");
        foreach(var (name,expected) in new[]{("Gold Coin",10000),("Silver Coin",100),("Copper Coin",1),("Unknown",17)})
            if(new Product{name=name,price=17}.UnitPrice!=expected)throw new Exception(name);
        Console.WriteLine("PASS inventory valuation, held and duplicate stacks, keys, cached gear and unreadable coins");
    }
}
