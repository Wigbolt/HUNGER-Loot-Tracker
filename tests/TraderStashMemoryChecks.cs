// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static void CheckTraderStashMemory(){
        var memory=new StashMemory();
        var top=new ShopGrid(0,1320);
        var down=top with {Scroll=152};
        StashCell Cell(int slot,string name,int? badge=null,int copper=5,int scroll=0)=>
            new(slot,new Rectangle(1301+(slot-1)%10*112,300+(slot-1)/10*152-scroll,106,106),
                new TraderBid("Items",1,name,badge,copper));
        StashList Twice(ShopGrid grid,params StashCell[] cells){
            memory.Observe(grid,cells);
            return memory.Observe(grid,cells);
        }
        int count=0;
        void Check(bool ok,string label){
            if(!ok)throw new Exception("Stash memory: "+label);
            count++;
        }
        var a=Cell(1,"Ammo",16);
        var b=Cell(11,"Bag");
        var c=Cell(21,"Ammo",16,scroll:152);
        var moved=b with {Bounds=Cell(11,"Bag",scroll:152).Bounds};
        var blank=a with {Bid=null,Empty=true};
        var unknown=blank with {Empty=false};

        var list=memory.Observe(top,[a,b]);
        Check(list.Items.Length==0 && list.Visible.Count==0,"first read");
        list=memory.Observe(top,[b,a]);
        Check(list.Items.SequenceEqual(new[]{new TraderQuote("Stash",1,"Ammo",16,5),
            new TraderQuote("Stash",11,"Bag",null,5)}),"absolute slots, not bid indices");
        Check(memory.Observe(null,[a]).Visible.Count==0,"lost grid");
        Check(memory.Observe(down,[]).Visible.Count==0,"in transit");
        list=Twice(down,moved,c);
        Check(list.Items.Length==3 && !list.Visible.ContainsKey(1) &&
            list.Visible[11]==moved.Bounds,"overlap and identical stacks");
        list=Twice(top,a,b);
        Check(list.Items.Length==3 && list.Visible[11]==b.Bounds && !list.Visible.ContainsKey(21),"scroll back");
        list=Twice(top,Cell(1,"Ammo"),b);
        Check(list.Items.Length==3 && list.Items[0].Badge==null,"hidden count is not a sale");
        list=Twice(top,a,b);
        Check(list.Items.Length==3 && list.Items[0].Badge==16,"restored count");
        list=Twice(top,unknown,b);
        Check(list.Items.Length==3 && !list.Visible.ContainsKey(1),"unknown is not empty");
        list=memory.Observe(top,[blank,b]);
        Check(!list.Visible.ContainsKey(1) && list.Items.Any(q=>q.Slot==21),"unconfirmed sale");
        memory.Observe(top,[unknown,b]);
        list=memory.Observe(top,[blank,b]);
        Check(list.Items.Any(q=>q.Slot==21),"interrupted confirmation");
        list=memory.Observe(top,[blank,b],1000);
        Check(list.Items.Single().Slot==11 && list.Visible.Count==1,"sale invalidates hidden rows");
        const string rescan="Stash changed · Scroll to rescan";
        Check(list.Status==rescan && memory.Observe(top,[blank,b],1150).Status==rescan,"rescan notice survives next scan");
        Check(memory.Observe(null,[],1300).Status==rescan,"rescan notice while scrolling");
        memory.Observe(down,[moved,c],1500);
        list=memory.Observe(down,[moved,c],3499);
        Check(list.Status==rescan && list.Items.Length==2 && list.Visible.Count==2,"scan continues during notice");
        Check(memory.Observe(down,[moved,c],3500).Status=="3 slots checked","notice expires without extending");
        list=Twice(top,a,b);
        Check(list.Items.Length==2,"previously empty slot refilled from offscreen");
        Twice(down,moved,c);
        Twice(top,Cell(1,"Ammo"),b);
        var less=Cell(1,"Ammo",6);
        list=memory.Observe(top,[less,b]);
        Check(!list.Visible.ContainsKey(1) && !list.Items.Any(q=>q.Slot==1),"stack in doubt");
        list=memory.Observe(top,[less,b]);
        Check(list.Items.Length==2 && list.Items[0].Badge==6,"confirmed stack change");
        Twice(down,moved,c);
        list=Twice(top,Cell(11,"Ammo",6),Cell(1,"Bag"));
        Check(list.Items.Select(q=>q.Name).SequenceEqual(new[]{"Bag","Ammo"}),"swap after sort");
        var repriced=Cell(1,"Bag",copper:8);
        list=memory.Observe(top,[repriced]);
        Check(list.Visible.Count==0 && !list.Items.Any(q=>q.Slot==1),"old price withdrawn");
        list=memory.Observe(top,[repriced]);
        Check(list.Items.Single().Copper==8 && list.Visible[1]==repriced.Bounds,"new price confirmed");
        list=Twice(top,a,blank);
        Check(list.Visible.Count==0,"conflicting observations of one slot");
        memory.Clear();
        list=memory.Observe(top,[a]);
        Check(list.Items.Length==0 && list.Status=="Scanning · 0 checked","session reset clears notice");
        Console.WriteLine($"PASS trader stash memory ({count} checks)");
    }
}
