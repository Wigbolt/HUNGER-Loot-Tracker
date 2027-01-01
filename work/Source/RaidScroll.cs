// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    readonly List<Expedition> matchingRuns=new();
    readonly RaidScroll raidScroll=new();
    int raidOffset,raidCapacity,raidStep,raidY,raidWheel;
    int LastRaidOffset=>Math.Max(0,matchingRuns.Count-raidCapacity);

    sealed class RaidScroll:Control {
        public Action<int> scroll;
        public int first,total,capacity;
        public Color TrackColor=AtlasRail,ThumbColor=AtlasGold;
        public int TrackWidth=6;
        int grab=-1;
        int ThumbHeight=>Math.Min(Height,Math.Max(24,Height*capacity/Math.Max(1,total)));
        int ThumbTop=>(int)((long)(Height-ThumbHeight)*first/Math.Max(1,total-capacity));
        public RaidScroll(){
            DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=false;BackColor=AtlasInk;
            AccessibleName="Scroll expeditions";AccessibleRole=AccessibleRole.ScrollBar;
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(BackColor);
            using var track=new SolidBrush(TrackColor);
            using var thumb=new SolidBrush(grab>=0?Color.Wheat:ThumbColor);
            g.FillRectangle(track,5,0,TrackWidth,Height);
            g.FillRectangle(thumb,5,ThumbTop,TrackWidth,ThumbHeight);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            if(e.Y<ThumbTop || e.Y>=ThumbTop+ThumbHeight)scroll(first+(e.Y<ThumbTop?-capacity:capacity));
            else {grab=e.Y-ThumbTop;Capture=true;Invalidate();}
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(grab>=0 && Height>ThumbHeight)
                scroll((int)Math.Round((e.Y-grab)*(double)(total-capacity)/(Height-ThumbHeight)));
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture){grab=-1;Invalidate();}
            base.OnMouseCaptureChanged(e);
        }
    }
    void BuildRaidList(){
        raidScroll.scroll=ScrollRaids;
        Controls.Add(raidScroll);
        MouseWheel+=(_,e)=>{
            if(atlasDetail!=null){atlasDetail.Wheel(e.Delta);return;}
            if(developerMode || page>1 || LastRaidOffset==0)return;
            raidWheel+=e.Delta;
            int steps=raidWheel/SystemInformation.MouseWheelScrollDelta;
            raidWheel%=SystemInformation.MouseWheelScrollDelta;
            ScrollRaids(raidOffset-steps);
        };
        foreach(RunButton b in reports){
            b.MouseUp+=(_,e)=>{
                if(e.Button!=MouseButtons.Right || b.run==null)return;
                var run=b.run;
                var menu=QuickMenu();
                void Item(string text,Action action)=>menu.Items.Add(new ToolStripMenuItem(text,null,delegate{action();}){
                    ForeColor=AtlasPaper,Padding=new Padding(8,5,8,5)});
                Item("View report",()=>OpenRun(run));
                Item("Timeline",()=>ShowTimeline(this,run));
                Item("Open folder",OpenReports);
                menu.Items.Add(new ToolStripSeparator());
                Item("Delete expedition…",()=>DeleteExpedition(this,run));
                menu.Closed+=delegate{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};
                menu.Show(b,e.Location);
            };
        }
    }
    void LayoutRaidList(int y){
        raidY=y;
        int space=ClientSize.Height-y-46;
        raidStep=Math.Clamp(space/5,48,55);
        raidCapacity=Math.Clamp(space/raidStep,1,reports.Length);
        matchingRuns.Clear();
        if(page<=1)foreach(var run in Runs){
            if(region>=0 && run.map!=Regions[region] || filter>0 && run.result!=filters[filter])continue;
            matchingRuns.Add(run);
        }
        raidWheel=0;
        raidOffset=Math.Clamp(raidOffset,0,LastRaidOffset);
        atlasRows=Math.Min(raidCapacity,matchingRuns.Count);
        raidScroll.Visible=LastRaidOffset>0;
        raidScroll.SetBounds(AtlasLeft+TableWidth-15,y,15,raidStep*raidCapacity);
        raidScroll.total=matchingRuns.Count;
        raidScroll.capacity=raidCapacity;
        for(int i=0;i<reports.Length;i++){
            reports[i].Visible=i<atlasRows;
            if(i<atlasRows)reports[i].SetBounds(AtlasLeft,y+i*raidStep,TableWidth-(LastRaidOffset>0?18:0),raidStep);
        }
        BindRaidRows();
    }
    void ScrollRaids(int offset){
        int next=Math.Clamp(offset,0,LastRaidOffset);
        if(raidOffset==next)return;
        raidOffset=next;
        BindRaidRows();
        Invalidate(new Rectangle(AtlasLeft+TableWidth-248,raidY-48,122,36));
    }
    void BindRaidRows(){
        raidScroll.first=raidOffset;
        raidScroll.Invalidate();
        for(int i=0;i<atlasRows;i++){
            var b=(RunButton)reports[i];
            var run=b.run=matchingRuns[raidOffset+i];
            if(run.partial)ReadNote(run);
            b.AccessibleName=RunStamp(run)+" "+run.map+" "+run.result+" "+FormatMoney(run.value);
            dashTips.SetToolTip(b,RunStamp(run)+" · "+FormatMoney(run.value)+(run.partial?"\nEstimated · "+ValueReason(run):"")+"\nClick for report · Right-click for options");
            b.Invalidate();
        }
    }
}
