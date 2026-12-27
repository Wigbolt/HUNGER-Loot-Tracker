// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    public static void CheckTraderStashPanel(){
        if(products.Count==0)Init();
        TraderPanel.CheckStashPanel();
    }

    sealed partial class TraderPanel {
        public static void CheckStashPanel(){
            using var p=new TraderPanel();
            var now=DateTimeOffset.UnixEpoch.AddDays(1);
            TraderQuote gold=new("Stash",7,"Gold Key",5,2560),silver=new("Stash",8,"Silver Key",1,1260);
            TraderQuote other=gold with {Slot=30,Badge=2};
            var list=new StashList([gold,silver],new(){
                [7]=new(1300,300,218,106),[30]=new(1600,300,106,106),[8]=new(1800,300,106,106)
            },"3 slots"){Slots=[gold with {Badge=3},other,silver]};
            var shop=new TraderShop("Louis",1,TimeSpan.FromMinutes(10),[]);
            TraderRow ask=new(0,"Bronze Key",5,360,false);
            var view=new TraderView(shop,[ask],[]);
            var bag=new TraderSnapshot(now,"Live","Louis",1,now.AddMinutes(10),
                [new("Items",1,"Copper",1,40)],[new("Stock",1,"Bronze Key",5,360)]);
            var saved=bag with {Inventory=list.Items,Stock=[]};
            void Show(StashList stash,TraderSnapshot visit,int offset=0){
                p.Prepare(view with {Stash=stash,ScrollY=stash==null?0:null,InventoryOffset=offset},
                    0,1,visit,null,null,null,now);
            }
            void Require(bool ok,string label){
                if(!ok)throw new Exception("Stash panel: "+label);
            }
            Show(null,bag);
            void ToggleLarge(){
                p.HandleClick(580,12);
                p.HandleClick(450,Tabs+10);
            }
            ToggleLarge();
            Require(p.expanded&&p.TopY==316,"large Sell not open");
            Show(list,saved);
            Show(null,null);
            Require(!p.expanded&&p.TopY>=494&&p.bag==null,"empty inventory still covered after stash");
            Show(null,bag);
            Require(p.Selection?.Name=="Copper","inventory did not recover");
            ToggleLarge();
            Show(list,saved);
            Show(list with {Visible=new()},saved);
            Require(p.expanded,"stash scrolling closed large Sell");
            Show(null,bag with {Source="Screen"});
            Require(!p.expanded,"provisional inventory still covered");
            Show(null,bag);
            ToggleLarge();
            p.HandleClick(200,12);
            Show(list,saved);
            Show(null,bag with {InventorySeen=false});
            Require(p.buying&&p.SelectedName==ask.Name&&!p.expanded,"Buy lost during Sell recovery");
            p.HandleClick(50,12);
            Show(null,bag);
            p.ApplySearch("Copper");
            Show(list,saved);
            Require(!p.buying&&p.search==""&&p.sell.Length==2&&p.Selection==gold,"inventory to stash");
            p.HandleClick(55,p.FooterY);
            Require(!p.Equipment,"stash status toggled equipment");
            using var layer=new Bitmap(2560,1440);
            using var g=Graphics.FromImage(layer);
            void Mark(){g.Clear(Color.Transparent);p.DrawMarkers(g);}
            bool InkAt(int x)=>layer.GetPixel(x,340).A>0;
            Mark();
            Require(InkAt(1298)&&InkAt(1520)&&InkAt(1598)&&!InkAt(1798),"wide and repeated stacks");
            var shifted=list with {Visible=new(){[30]=new(1600,300,106,106)}};
            Show(shifted,saved,112);
            Mark();
            Require(!InkAt(1298)&&!InkAt(1598)&&InkAt(1710),"visible and displaced slots");
            using var capture=new Bitmap(2560,1440);
            using(var pixels=Graphics.FromImage(capture))pixels.FillRectangle(Brushes.Blue,shifted.Visible[30]);
            p.CacheIcons(capture);
            Require(p.icons[gold].GetPixel(40,40).B==255&&!p.icons.ContainsKey(silver),"visible stack supplies icon");
            p.Prepare(view with {Stash=shifted,ScrollY=null,InventoryOffset=640},0,.5f,saved,null,null,null,now);
            g.ScaleTransform(.5f,.5f);
            Mark();
            Require(layer.GetPixel(1439,170).A>0&&layer.GetPixel(799,170).A==0,"physical offset at 720p");
            g.ResetTransform();
            Show(shifted,saved);
            g.Clear(Color.Transparent);
            p.DrawFilterBar(g);
            Require(layer.GetPixel(10,10).A==0,"inventory filters painted on stash");
            p.PaintVizier(g);
            p.ApplySearch("Silver");
            Require(p.Selection==silver,"search");
            p.HandleClick(200,12);
            Require(p.buying&&p.SelectedName==ask.Name,"shop offers");
            Show(null,bag);
            Require(p.icons.Count==0,"stash icon leaked into inventory");
            Show(list,saved);
            Require(p.buying&&p.SelectedName==ask.Name,"Buy lost during list changes");
            p.HandleClick(50,12);
            Require(p.Selection==gold&&p.search=="","old search restored");
            var moved=list with {Items=[silver with {Slot=7},other]};
            Show(moved,saved with {Inventory=moved.Items});
            Require(p.Selection==other,"representative slot changed");
            var missing=list with {Items=[silver with {Slot=30}]};
            Show(missing,saved with {Inventory=missing.Items});
            Require(p.Selection==null,"reused slot inherited selection");
            Show(list,saved);
            Require(p.Selection==gold,"selection did not recover");
            var local=new TraderRate("Louis",1,100,now.AddHours(1));
            var rival=new TraderRate("Eloise",1,110,now.AddHours(1));
            Require(p.StashMark(gold)==MarkKind.Listed,"unknown comparison");
            p.ranks=[rival,local];
            Require(p.StashMark(gold)==MarkKind.Excluded,"better elsewhere");
            p.ranks=[local,rival with {Roll=90}];
            Require(p.StashMark(gold)==MarkKind.Selected&&p.StashMark(gold with {Copper=1})==MarkKind.Listed,"local or inconsistent");
            p.Symbols=1;
            Mark();
            Require(InkAt(1298)&&InkAt(1598)&&!InkAt(1798),"selection-only stack highlights");
            p.Symbols=2;
            Mark();
            Require(!InkAt(1298)&&!InkAt(1598),"hidden markers");
            p.Symbols=0;
            var restore=p.Bookmark();
            Show(null,bag);
            restore(p);
            Require(p.SelectedName=="Copper"&&!p.InStash,"return to bag");
            Console.WriteLine("PASS stash selection, search, tabs, visibility, repeated stacks, wide markers and rates");
        }
    }
}
