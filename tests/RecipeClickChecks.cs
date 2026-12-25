// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Build Tracker.csproj with -p:Harness=RaidChecks -p:StartupObject=RecipeClickChecks.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

class RecipeClickChecks {
    [STAThread] static void Main(){
        FixtureInput.GuardBenchmark();
        Loot.CheckRecipeClicks();
    }
}

partial class Loot {
    public static void CheckRecipeClicks(){
        Init();
        viewLeft=SystemInformation.VirtualScreen.Left-5000;
        foreach(float zoom in new[]{.75f,1f,1.5f})
        foreach(bool gpu in new[]{true,false})
        foreach(int drop in new[]{78,238,350}){
            scale=zoom;
            using var layer=new PriceLayer();
            layer.CheckRecipeClick(gpu,drop);
        }
    }
    partial class PriceLayer {
        sealed class PaintObserver:NativeWindow {
            public bool painted;
            protected override void WndProc(ref Message m){
                base.WndProc(ref m);
                if(m.Msg==15)painted=true;
            }
        }
        public void CheckRecipeClick(bool gpu,int drop){
            allowSlide=gpu;
            SetCanvas(new Rectangle(viewLeft,0,(int)Math.Ceiling(1006*scale),(int)Math.Ceiling(1440*scale)));
            if(gpu)PrepareSlide();
            shown.Add(new TagPrice{x=451,y=533,width=106,product=products.Find(p=>p.name=="Flour"),qty=10});
            labels=shown;
            FitLayer(0);
            Show();
            Refresh();
            SelectCraft(new Point(465,552),true);
            Shift(drop);
            ExpandLayer();
            Refresh();
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<250){Application.DoEvents();Thread.Sleep(1);}
            if(target?.Visible!=true || gpu!=(slide?.Visible==true))throw new Exception("Slide did not settle");
            var observer=new PaintObserver();
            observer.AssignHandle(Handle);
            bool gap=false;
            if(gpu)slide.VisibleChanged+=(_,_)=>{if(!slide.Visible && (!observer.painted || Opacity==0))gap=true;};
            var before=Bounds;
            try{
                ToggleRecipe(0);
                Update();
                if(gap || !observer.painted || details.IsEmpty || target?.Visible!=true || slide?.Visible==true ||
                   details.Top*scale<inset || details.Bottom*scale>inset+Height || Bounds!=before)
                    throw new Exception($"Recipe handoff {scale} {gpu} {drop} {details} {Bounds}");
                ToggleRecipe(0);
                Update();
                if(!details.IsEmpty || selection!=-1)throw new Exception("Details not closed");
                ClearAll();
                if(Visible || target.Visible || slide?.Visible==true)throw new Exception("Orphan window");
            }finally{observer.ReleaseHandle();}
            Console.WriteLine($"PASS recipe click {scale} slide={gpu} drop={drop}");
        }
    }
}
