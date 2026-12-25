// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Linq;

partial class Loot {
    public static int CheckTraderSelection(){
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var view=new TraderView(new TraderShop("Eloise",3,TimeSpan.FromMinutes(8),[]),[]);
        foreach(bool buy in new[]{false,true}){
            int count=buy?12:35;
            var rows=Enumerable.Range(0,count).Select(i=>new TraderQuote(buy?"Stock":"Items",
                1+i*(buy?2:1),i==0?null:$"Item {i:00}",1,100+i)).ToArray();
            using var panel=new TraderPanel();
            void Scan(string title){
                var list=rows.ToArray();
                list[0]=list[0] with {Name=title,TooltipOnly=title!=null};
                var snapshot=new TraderSnapshot(now,"Live","Eloise",3,now.AddMinutes(8),
                    buy?[]:list,buy?list:[]);
                panel.ExpireLateTitles(snapshot);
                panel.Prepare(view,0,1f,snapshot,null,null,null,now);
            }
            Scan(null);
            if(buy)panel.HandleClick(200,12);
            panel.HandleClick(120,103); // Sort by name, unknown title first.
            panel.HandleClick(120,125); // Select the unresolved slot.
            Scan("Zinc");
            if(panel.SelectedName!="Zinc")throw new Exception("Selection changed after hover");
            panel.HandleClick(120,panel.FooterY-32); // Last visible row.
            if(panel.SelectedName!="Zinc")throw new Exception("Resolved title left the viewport");
            panel.HandleClick(630,12); // Retract while folded, then reopen.
            Scan(null);
            panel.HandleClick(630,12);
            panel.HandleClick(120,125);
            if(panel.SelectedName!=null)throw new Exception("Retracted title left the viewport");
            panel.HandleClick(643,panel.FooterY-26); // Intentionally scroll away.
            Scan("Amber");
            panel.HandleClick(120,panel.FooterY-32);
            if(panel.SelectedName!=rows[^1].Name)throw new Exception("A scan undid manual scrolling");
        }
        Console.WriteLine("PASS Buy and Sell selection across title resolution, retraction and manual scrolling");
        return 0;
    }
}
