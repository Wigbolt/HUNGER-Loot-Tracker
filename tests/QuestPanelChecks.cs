// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Linq;

partial class Loot {
    sealed partial class RouteView {
        public void CheckExit(int x,int y)=>OnMouseClick(new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,x,y,0));
        public void CheckRoute(string folder){
            using var bmp=new System.Drawing.Bitmap(820,560);
            void PaintView()=>DrawToBitmap(bmp,new System.Drawing.Rectangle(0,0,820,560));
            void ClickAt(int x,int y){
                OnMouseClick(new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,x,y+60,0));
                PaintView();
            }
            PaintView();
            bmp.Save(System.IO.Path.Combine(folder,id+".png"));
            if(!Ready || TabStop || CanSelect)throw new Exception("Map failed "+id,Failure);
            if(id=="cleansing-fire"){
                ClickAt(567,288);
                if(Target.Step!=2)throw new Exception("Map step");
                ClickAt(730,362);
                if(Target.Step!=3)throw new Exception("Map next");
                ClickAt(580,362);
                if(Target.Step!=2)throw new Exception("Map previous");
            }
            var selected=Target;
            void Wheel(int delta,int expected,int x=225){
                var e=new System.Windows.Forms.HandledMouseEventArgs(System.Windows.Forms.MouseButtons.None,0,x,200,delta);
                OnMouseWheel(e);
                if(!e.Handled || scale!=expected || Target!=selected)throw new Exception("Map wheel "+delta+" expected "+expected);
            }
            Wheel(-120,1);
            Wheel(120,1,600);
            Wheel(60,1);
            Wheel(60,2);
            Wheel(120,4);
            Wheel(120,4);
            Wheel(-120,2);
            Wheel(-120,1);
            Wheel(120,2);
            Wheel(-120,1);
            ClickAt(560,410);
            ClickAt(560,410);
            if(scale!=4)throw new Exception("Map zoom");
            bmp.Save(System.IO.Path.Combine(folder,id+"-zoom.png"));
            ClickAt(585,29);
        }
    }
    internal static void CheckMaps(string folder){
        Init();
        foreach(var id in new[]{"sweet-nothings","the-gavroche-family","cleansing-fire"}){
            using var form=new System.Windows.Forms.Form{ClientSize=new(820,560)};
            bool desktop=id=="sweet-nothings";
            int backs=0,exits=0;
            using var v=(RouteView)QuestMap(id,()=>backs++,desktop?null:()=>exits++);
            form.Controls.Add(v);
            _=form.Handle;_=v.Handle;
            for(int i=0;i<200 && !v.Ready && v.Failure==null;i++){
                System.Windows.Forms.Application.DoEvents();
                System.Threading.Thread.Sleep(100);
            }
            v.CheckRoute(folder);
            if(backs!=1 || exits!=0)throw new Exception("Map back");
            v.CheckExit(34,92);
            if(backs!=1 || exits!=0)throw new Exception("Map surface was clickable as an exit");
            v.CheckExit(34,32);
            v.CheckExit(754,32);
            if(backs!=(desktop?3:1) || exits!=(desktop?0:2))throw new Exception("Map exit");
        }
        PreviewQuestHelper(System.IO.Path.Combine(folder,"SeeingHelper.png"),["seeing-clearly","where-the-rye-still-grows","sweet-nothings"]);
        Console.WriteLine("PASS 3 maps, steps, previous/next, wheel/button zoom, return and exit");
    }
    sealed partial class QuestPanel {
        public void CheckTab(string folder,int width){
            if(!Visible || list.Items.Count!=99 || Current<0)throw new Exception("Quest page failed to load");
            foreach(string query in new[]{"Under The Skin",QuestTitle(questIds.Value["under-the-skin"])}){
                search.Text=query;
                if(!visible.Any(i=>goals[i].Id=="under-the-skin"))throw new Exception("Quest search "+query);
            }
            search.Text="unmatchedtest123456";
            if(Current!=-1 || track.Visible || items.Visible)throw new Exception("Empty quest search");
            search.Clear();
            if(guides.Count!=99 || goals.Any(q=>!guides.ContainsKey(q.Id)) ||
                destinations.Any(e=>!guides.ContainsKey(e.Key) || e.Value.Any(p=>p.X<0 || p.Y<0 || p.X>=4096 || p.Y>=4096 || p.Step<1 || (stepNames.TryGetValue(e.Key,out var names) && p.Step>names.Length))))
                throw new Exception("Invalid quest guide");
            Fill(goals.FindIndex(g=>g.Id=="sweet-nothings"));
            if(!mapButton.Visible || items.Visible || !instructions.Visible || !rewards.Visible)throw new Exception("Sweet Nothings guide");
            SaveAtlasFrame(owner,folder,"Sweet-"+width);
            Fill(goals.FindIndex(g=>g.Id=="seeing-clearly"));
            if(mapButton.Top<instructions.Bottom || mapButton.Bottom>rewardHeading.Top ||
                combined.Bounds.IntersectsWith(field) || done.Right>right.Right || combined.Bottom>right.Top)
                throw new Exception("Quest detail controls overlap");
            SaveAtlasFrame(owner,folder,"Seeing-"+width);
            mapButton.PerformClick();
            if(route is not RouteView || !route.Visible)throw new Exception("Preview did not open the map");
            Arrange();
            if(Controls.GetChildIndex(route)!=0)throw new Exception("Quest search obscured the map after layout");
            CloseRoute();
            if(Selected?.Id!="seeing-clearly" || !mapButton.Enabled)throw new Exception("Preview lost selection");
            ApplyJournal(goals,new("timed-active",["gardons-fort","signs-of-life","the-right-kind-of-smoke"]),DateTime.UtcNow);
            types[1].PerformClick();
            if(list.Items.Count==0 || visible.Any(i=>Kind(goals[i])!="story"))throw new Exception("Story type button");
            types[2].PerformClick();
            if(list.Items.Count!=32 || visible.Any(i=>Kind(goals[i])!="daily"))throw new Exception("Daily type button");
            Fill(goals.FindIndex(g=>g.Id=="where-the-rye-still-grows"));
            SaveAtlasFrame(owner,folder,"Rye-"+width);
            Fill(goals.FindIndex(g=>g.Id=="gardons-fort"));
            if(list.Items.Count!=32 || needs.Length!=3 || !track.Visible || !items.Visible)
                throw new Exception("Daily details");
            using(var bmp=new System.Drawing.Bitmap(items.Width,items.Height)){
                items.DrawToBitmap(bmp,items.ClientRectangle);
                for(int col=1;col<=3;col++){
                    int start=columns.Right-items.Left-P(58)*col;
                    bool drawn=false;
                    for(int x=start;x<start+P(58);x++)
                        for(int y=0;y<items.ItemHeight;y++)if(bmp.GetPixel(x,y).R>145)drawn=true;
                    if(!drawn)throw new Exception("Missing quantity column "+col);
                }
            }
            SaveAtlasFrame(owner,folder,"Daily-"+width);
            tabs[1].PerformClick();
            combined.PerformClick();
            if(list.Items.Count!=3 || needs.Length!=4 || track.Visible || done.Visible)
                throw new Exception("Aggregate daily needs");
            combined.PerformClick();
            kind=filter=0;
            Sync(true);
        }
    }
}
