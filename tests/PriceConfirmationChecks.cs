using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class PriceConfirmationChecks {
    [STAThread] static void Main(){
        FixtureInput.GuardBenchmark();
        Loot.CheckPriceConfirmation();
    }
}

partial class Loot {
    public static void CheckPriceConfirmation(){
        Init();
        scale=1;
        viewLeft=SystemInformation.VirtualScreen.Left-5000;
        using var app=new Loot();
        using var frame=new Bitmap(1006,1440);
        var p=app.prices;
        p.SetCanvas(new Rectangle(viewLeft,0,1006,1440));
        TagPrice Tag(string name,int x)=>new TagPrice{x=x,y=533,width=106,product=products.Find(q=>q.name==name),qty=1};
        var a=Tag("Flour",451);
        var b=Tag("Woodchips",563);
        void Check(int delay,int count,params TagPrice[] rows){
            p.RefreshTags(frame,new List<TagPrice>(rows),Point.Empty,false);
            p.Update();
            int actual=app.ConfirmationDelay(65,false,false);
            if(actual!=delay || p.shown.Count!=count || p.TakePriceCheck())
                throw new Exception($"Expected {delay}ms and {count} labels, got {actual}ms and {p.shown.Count}");
        }
        Check(25,0,a);
        Check(65,0);
        Check(25,0,a);
        Check(65,1,a);
        Check(65,1,a);
        Check(25,1,a,b);
        Check(65,2,a,b);
        Check(65,0);
        // A recently confirmed slot can return immediately from memory.
        Check(65,1,b);
        p.ClearAll();
        Check(25,0,a);
        Check(65,1,a);
        Check(65,0);
        Check(25,0,b);
        Check(65,1,b);
        p.ClearAll();
        for(int i=0;i<32;i++)Check(i<2?25:65,0,i%2==0?a:b);
        p.ClearAll();
        Check(25,0,a);
        p.ClearAll();
        p.CheckIneligible(a);
        Console.WriteLine("PASS confirmation, interruption, addition, replacement, noise, reset and exclusions");
    }

    partial class PriceLayer {
        public void CheckIneligible(TagPrice a){
            void Expect(bool fast,bool pressed=false){
                PlanPriceCheck(new List<TagPrice>{a},new List<TagPrice>(),pressed);
                if(TakePriceCheck()!=fast)throw new Exception("Unexpected confirmation request");
            }
            Expect(false,true);
            a.held=true; Expect(false); a.held=false;
            a.behindTooltip=true; Expect(false); a.behindTooltip=false;
            a.qty=0; Expect(false); a.qty=1;
            PlanPriceCheck(new List<TagPrice>{a},new List<TagPrice>(),false);
            CancelPriceCheck();
            if(TakePriceCheck())throw new Exception("Stale confirmation");
            scrollRow=1;
            try{Expect(true); Expect(false);}
            finally{scrollRow=0;}
        }
    }
}
