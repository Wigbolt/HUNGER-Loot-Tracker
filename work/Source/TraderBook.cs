// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    void ShowTraderHistory(){
        try{
            var history=TraderJournal.Load(HistoryDirectory,out int skipped);
            Pilot.History=StartHistoryLoad(HistoryDirectory);
            using var book=TraderBook(history,skipped,Pilot);
            book.ShowDialog(this);
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
            MessageBox.Show(this,"Could not open your local trader history.","Trader history");
        }
    }

    static Form TraderBook(TraderSnapshot[] history,int skipped,TraderPilot pilot=null){
        // Resolve labels in chronological order before applying any UI filters.
        // Keep the measurements and the uploader's inputs untouched.
        var titles=new BestQuotes();
        var stockHistory=history.OrderBy(s=>s.Seen).Select(s=>{
            titles.Add(s);
            return s with {Stock=s.Stock.Select(q=>titles.DisplayOffer(s,q)).ToArray()};
        }).Reverse().ToArray();
        var bodyFont=new Font("Segoe UI",10f);
        var headingFont=new Font("Georgia",19f);
        var tableFont=new Font("Segoe UI",10.5f);
        var book=new Form{Text="HUNGER Buddy   /   Trader history",BackColor=AtlasInk,ForeColor=Paper,
            StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,ClientSize=new(1020,668),
            MinimumSize=new Size(880,490),Font=bodyFont};
        var heading=new Label{Text="Trader history",Bounds=new(22,16,360,38),ForeColor=Gold,
            Font=headingFont};
        var summary=new Label{Bounds=new(386,16,608,38),TextAlign=ContentAlignment.MiddleRight,
            ForeColor=DashMuted,Anchor=AnchorStyles.Top|AnchorStyles.Right};
        ComboBox Filter(int x,int width,params string[] items){
            var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                Bounds=new(x,72,width,32),BackColor=DashPanel,ForeColor=Paper};
            box.Items.AddRange(items);
            box.SelectedIndex=0;
            book.Controls.Add(box);
            return box;
        }
        var side=Filter(24,184,"My inventory","Trader stock");
        var vendor=Filter(222,212,"All traders");
        vendor.Items.AddRange(history.Select(s=>s.Vendor).Distinct().Order().ToArray());
        var range=Filter(448,208,"Latest visit","Latest per trader","All observations","Best observed","Community","Local estimates");
        var search=new TextBox{PlaceholderText="Search items",Bounds=new(672,72,322,32),
            BackColor=DashPanel,ForeColor=Paper,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        var table=new ListView{View=View.Details,FullRowSelect=true,HideSelection=false,MultiSelect=false,
            Bounds=new(24,120,970,470),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom,
            BackColor=DashPanel,ForeColor=Paper,BorderStyle=BorderStyle.None,Font=tableFont};
        foreach(var (label,w) in new[]{("Item",218),("Badge",67),("Bid",115),("Trader",168),("Rep",54),
            ("Slot",112),("Observed",151),("Source",95),("Restock",150)})
            table.Columns.Add(label,w);
        var note=new Label{Bounds=new(24,606,758,56),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom,
            ForeColor=DashMuted,Text="Prices shown in game, not confirmed trades. A badge can mean capacity. " +
                "Only visible slots are scanned.\n"+(skipped>0?$"{skipped} unreadable history files skipped.":
                "Click the price column to compare offers. Item names are based on icons or hover text.")};
        book.Controls.AddRange([heading,summary,search,table,note]);
        var hint=note.Text;
        var settings=new Button{Bounds=new(788,606,206,40),Anchor=AnchorStyles.Right|AnchorStyles.Bottom,
            FlatStyle=FlatStyle.Flat,ForeColor=Gold,Text="Community · Off"};
        book.Controls.Add(settings);
        bool byPrice=false,descending=false;
        void Populate(){
            bool stock=side.SelectedIndex==1;
            bool remote=range.SelectedIndex==4, model=range.SelectedIndex==5;
            settings.Text="Community · "+(pilot?.Mode switch{1=>"Read",2=>"Share",_=>"Off"});
            note.Text=remote?$"{pilot?.Status??"Off"}   ·   Requires two matching reports at the same rank and restock.\n"+
                "Bids are estimates. Check your reputation. Search to price items outside your bag.":
                model?"Estimates from your unexpired visits. Search any item by name.\nOnly available for inventory bids.":hint;
            table.Columns[2].Text=(stock?"Asking":remote || model?"Est. bid":"Bid")+(byPrice?(descending?"  ↓":"  ↑"):"");
            var input=remote || model?CommunityPrices(history,pilot?.Prices??[],model,search.Text,DateTimeOffset.UtcNow):
                stock?stockHistory:history;
            var list=input.Where(s=>(stock || s.InventorySeen) && (vendor.SelectedIndex==0 || s.Vendor==vendor.Text));
            if(range.SelectedIndex==0)list=list.Take(1);
            if(range.SelectedIndex==1)list=list.DistinctBy(s=>s.Vendor);
            var query=from visit in list
                      from q in stock?visit.Stock:visit.Inventory
                      where (q.Name??"Unknown").Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)
                      select (visit,q);
            if(range.SelectedIndex==3)
                query=query.Where(x=>x.q.Name!=null && x.q.Copper.HasValue)
                    .OrderBy(x=>stock?x.q.Copper:-x.q.Copper).DistinctBy(x=>(x.q.Name,x.q.Badge)).OrderBy(x=>x.q.Name);
            if(byPrice)query=query.OrderBy(x=>x.q.Copper==null).ThenBy(x=>descending?-x.q.Copper:x.q.Copper);
            table.BeginUpdate();
            try{
                table.Items.Clear();
                foreach(var (visit,q) in query){
                    var slot=q.Slot==0?"—":stock?$"{(q.Slot-1)/20+1} / {(q.Slot-1)%20/2+1}":q.Section+" "+q.Slot;
                    var row=new ListViewItem(new[]{q.Name??"Unknown",q.Badge?.ToString()??"—",
                        q.Copper is int p?InventoryValuation.FormatMoney(p):"—",visit.Vendor,visit.Rank.ToString(),slot,
                        visit.Seen==default?"—":visit.Seen.LocalDateTime.ToString("dd MMM yy HH:mm:ss"),visit.Source,
                        visit.Restock?.LocalDateTime.ToString("dd MMM HH:mm:ss")??"—"}){UseItemStyleForSubItems=false};
                    if(table.Items.Count%2==0)foreach(ListViewItem.ListViewSubItem cell in row.SubItems)cell.BackColor=AtlasInk;
                    row.SubItems[2].ForeColor=stock?Gold:SuccessInk;
                    table.Items.Add(row);
                }
            }finally{table.EndUpdate();}
            summary.Text=remote || model?$"{table.Items.Count} prices   /   {(stock?"Trader stock":"Estimated bids")}":
                history.Length==0?"Open a trader in HUNGER to start tracking.":
                $"{table.Items.Count} rows    /    {history.Length} local snapshots    /    {history.Select(s=>s.Vendor).Distinct().Count()} traders";
        }
        async void RefreshPilot(){
            if(pilot==null)return;
            await pilot.Refresh();
            if(!book.IsDisposed)Populate();
        }
        settings.Click+=delegate{
            if(pilot==null)return;
            PilotOptions(book,pilot);
            if(pilot.Mode!=0)range.SelectedIndex=4;
            Populate();
            RefreshPilot();
        };
        var timer=new System.Windows.Forms.Timer{Interval=30000};
        timer.Tick+=delegate{if(range.SelectedIndex>=4)RefreshPilot();};
        book.Shown+=delegate{timer.Start();RefreshPilot();};
        book.Disposed+=delegate{
            timer.Dispose();
            tableFont.Dispose();
            headingFont.Dispose();
            bodyFont.Dispose();
        };
        side.SelectedIndexChanged+=delegate{Populate();};
        range.SelectedIndexChanged+=delegate{Populate();};
        vendor.SelectedIndexChanged+=delegate{Populate();};
        search.TextChanged+=delegate{Populate();};
        table.ColumnClick+=(_,e)=>{
            if(e.Column==2){descending=!byPrice || !descending;byPrice=true;}
            else byPrice=false;
            Populate();
        };
        Populate();
        return book;
    }
}
