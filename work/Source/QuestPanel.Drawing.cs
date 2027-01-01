// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    sealed partial class QuestPanel {
        Font face;
        readonly PreviewButton mapButton=new();
        readonly Label instructions=new(){ForeColor=AtlasPaper,BackColor=PanelInk,AutoEllipsis=true,UseMnemonic=false};
        readonly RewardStrip rewards=new(){BackColor=PanelInk};
        readonly Panel brief=new(){BackColor=PanelInk,AutoScroll=true};
        readonly Label objectiveHeading=new(){ForeColor=AtlasGold,BackColor=PanelInk,Text="OBJECTIVE"};
        readonly Label rewardHeading=new(){ForeColor=AtlasGold,BackColor=PanelInk,Text="REWARDS"};
        QuestGuide Guide=>aggregate?null:guides.GetValueOrDefault(Selected?.Id??"");
        int LayoutGuide(int top,int bottom,int x,int width){
            var guide=Guide;
            brief.Visible=guide!=null;
            if(guide==null)return top;
            if(mapButton.Quest!=Selected.Id)brief.AutoScrollPosition=Point.Empty;
            mapButton.Quest=Selected.Id;
            mapButton.Pixels=P(14);
            mapButton.Invalidate();
            instructions.Text=guide.Objective;
            int y=0;
            int rowWidth=width-SystemInformation.VerticalScrollBarWidth-P(3);
            int HeightFor(Label label)=>TextRenderer.MeasureText(label.Text,Font,new Size(rowWidth-P(6),10000),
                TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+P(6);
            int first=HeightFor(instructions);
            int second=rewards.Measure(guide,rowWidth,P(14),P(45));
            int max=bottom-top-(needs.Length>0?P(88):0);
            bool located=HasQuestMap(Selected.Id);
            int card=located?Math.Clamp(max-first-second-P(82),P(85),P(168)):0;
            int height=P(26)+first+(located?card+P(6):0)+P(44)+second;
            brief.SetBounds(x,top,width,Math.Max(P(46),Math.Min(max,height)));
            brief.SuspendLayout();
            void Put(Control label,int h){
                label.SetBounds(0,y+brief.AutoScrollPosition.Y,rowWidth,h);
                y+=h;
            }
            Put(objectiveHeading,P(26));
            Put(instructions,first);
            mapButton.Visible=located;
            if(located){y+=P(6);Put(mapButton,card);}
            y+=P(16);
            Put(rewardHeading,P(28));
            Put(rewards,second);
            brief.AutoScrollMinSize=new Size(0,y);
            brief.ResumeLayout();
            return brief.Bottom+P(3);
        }
        float zoom;
        Rectangle header,field,left,right,columns;
        int P(int n)=>(int)Math.Round(n*zoom);
        void Arrange(){
            if(Width<550 || Height<400)return;
            float next=Math.Min(DeviceDpi/96f,Math.Min(Width/646f,Height/526f));
            if(next!=zoom){
                zoom=next;
                var old=face;
                Font=face=UiFont.Pixels(P(14),UiFont.Weight.Semibold);
                old?.Dispose();
            }
            int pad=P(Width/zoom<880?16:30),gap=P(12),w=Width-2*pad;
            header=new(pad,P(19),w,P(40));
            edit.SetBounds(header.Right-P(116),header.Top,P(116),header.Height);
            int group=header.Left+P(105);
            int segment=Math.Min(P(95),(edit.Left-gap-group-P(108))/3);
            for(int i=0;i<types.Length;i++)types[i].SetBounds(group+i*segment,header.Top,segment-P(3),header.Height);
            category.SetBounds(group+types.Length*segment,header.Top,P(108),header.Height);
            int y=header.Bottom+P(12);
            int combinedWidth=P(142);
            int step=Math.Min(P(136),(w-P(148)-combinedWidth)/4);
            bool narrow=step<P(98);
            if(narrow)step=(w-combinedWidth-P(4))/4;
            for(int i=0;i<4;i++)tabs[i].SetBounds(pad+i*step,y,step-P(4),P(35));
            combined.SetBounds(pad+4*step,y,combinedWidth,P(35));
            int leftWidth=Math.Clamp(w*36/100,P(218),P(361));
            int searchWidth=narrow?leftWidth:Math.Min(P(320),w-4*step-combinedWidth-P(8));

            field=narrow?new(pad,y+P(47),searchWidth,P(38)):new(header.Right-searchWidth,y,searchWidth,P(35));
            search.SetBounds(field.Left+P(38),field.Top+(field.Height-search.PreferredHeight)/2,field.Width-P(50),search.PreferredHeight);
            prompt.Bounds=search.Bounds;
            if(route==null)prompt.BringToFront();
            int top=combined.Bottom+P(12),h=Height-top-P(69);
            left=new(pad,top,leftWidth,h);
            right=Rectangle.FromLTRB(left.Right+gap,top,header.Right,top+h);
            int inset=P(13),button=P(34);

            int actionY=right.Bottom-button-P(12);
            int table=LayoutGuide(top+P(96),actionY-P(10),right.Left+inset,right.Width-2*inset);
            columns=new(right.Left+inset,table,right.Width-inset-P(18),P(33));
            int count=!aggregate && Selected is {Id:not null,Locked:true}?3:2;
            int slot=(right.Width-2*inset-P(6)*(count-1))/count;
            track.SetBounds(columns.Left,actionY,slot,button);
            done.SetBounds(track.Right+P(6),actionY,slot,button);
            if(count==3)auto.SetBounds(done.Right+P(6),actionY,slot,button);
            void SizeList(ShopOffersPanel.ShopList box,RaidScroll bar,Rectangle panel,int start,int bottom,int row){
                box.Visible=box.Items.Count>0;
                int line=P(row);
                if(box.Items.Count==0){bar.Hide();return;}
                int available=bottom-start;
                if(available>=line)bottom=start+available/line*line;
                if(box.ItemHeight!=line)box.ItemHeight=line;
                int width=box.Items.Count*line>bottom-start?P(14):0;
                box.SetBounds(panel.Left+1,start,panel.Width-2-width,bottom-start);
                bar.SetBounds(box.Right,start,width,box.Height);
                ShopOffersPanel.BindScrollBar(box,bar);
            }
            SizeList(list,leftBar,left,top+P(42),left.Bottom-1,55);
            SizeList(items,rightBar,right,columns.Bottom,aggregate?right.Bottom-P(6):actionY-P(10),50);
            daily.SetBounds(pad,Height-P(35),w,P(26));
            Invalidate(true);
        }
        void TextAt(Graphics g,string value,Rectangle bounds,int px,Color color,bool bold=false,bool end=false){
            if(bounds.Width<=0 || bounds.Height<=0)return;
            DashText(g,value,bounds,P(px),color,bold,false,end);
        }
        void DrawQuest(object sender,DrawItemEventArgs e){
            if(e.Index<0 || e.Index>=visible.Count || binding)return;
            var q=goals[visible[e.Index]];
            var r=e.Bounds;
            var g=e.Graphics;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using var bg=new SolidBrush(selected?SelectedInk:PanelInk);
            using var pen=new Pen(Rule);
            g.FillRectangle(bg,r);
            g.DrawLine(pen,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
            if(selected){
                using var edge=new SolidBrush(AtlasGold);
                g.FillRectangle(edge,r.Left,r.Top,P(3),r.Height);
            }
            string mark=q.State switch{QuestState.Tracking=>"◆",QuestState.Done=>"✓",_=>"○"};
            var color=q.State switch{QuestState.Tracking=>AtlasGold,QuestState.Done=>SuccessInk,_=>AtlasSoft};
            TextAt(g,mark,new(P(10),r.Top,P(20),r.Height),15,color,true);
            int x=P(32),w=r.Width-x-P(6);
            var def=questIds.Value.GetValueOrDefault(q.Id??"");
            TextAt(g,def==null?q.Name:QuestTitle(def),new(x,r.Top+P(4),w,P(25)),15,selected?AtlasGold:AtlasPaper,true);
            TextAt(g,def==null?KindName(q):QuestNpc(def.Giver)+"  ·  "+KindName(q),new(x,r.Top+P(27),w,P(22)),13,AtlasSoft);
        }
        void Amounts(Graphics g,int y,int h,string need,string seen,string missing,Color color,bool row=false){
            int w=P(58);
            for(int i=0;i<3;i++){
                string value=i==0?need:i==1?seen:missing;
                TextAt(g,value,new(columns.Right-(row?items.Left:0)-(3-i)*w,y,w,h),row?15:12,i==2?color:AtlasSoft,true,true);
            }
        }
        void DrawNeed(object sender,DrawItemEventArgs e){
            if(e.Index<0 || e.Index>=needs.Length)return;
            var n=needs[e.Index];
            var r=e.Bounds;
            var g=e.Graphics;
            using var bg=new SolidBrush(e.Index%2==0?Ink:PanelInk);
            g.FillRectangle(bg,r);
            int size=P(35);
            PriceLayer.Tile(g,new(P(11),r.Top+(r.Height-size)/2,size,size),n.Item);
            TextAt(g,QuestItem(n.Item),new(P(55),r.Top,columns.Width-P(216),r.Height),15,AtlasPaper,true);
            Amounts(g,r.Top,r.Height,n.Required.ToString(),n.Seen.ToString(),n.Missing==0?"✓":
                (n.Partial?"≤ ":"")+n.Missing,n.Missing==0?SuccessInk:AtlasGold,true);
        }
        protected override void OnPaint(PaintEventArgs e){
            if(zoom==0)return;
            var g=e.Graphics;
            TextAt(g,"Quests",new(header.Left,header.Top,types[0].Left-header.Left-P(6),header.Height),25,AtlasPaper,true);
            foreach(var r in new[]{left,right,field})DashBox(g,r,PanelInk,Rule,4);
            using(var glass=new Pen(AtlasSoft,Math.Max(1,zoom))){
                g.DrawEllipse(glass,field.Left+P(12),field.Top+P(12),P(12),P(12));
                g.DrawLine(glass,field.Left+P(22),field.Top+P(22),field.Left+P(28),field.Top+P(28));
            }
            using var rule=new Pen(Rule);
            if(field.Top<left.Top)TextAt(g,"QUESTS"+"   "+visible.Count,new(left.Left+P(13),left.Top,left.Width-P(23),P(42)),13,AtlasGold,true);
            g.DrawLine(rule,left.Left,left.Top+P(41),left.Right,left.Top+P(41));
            if(visible.Count==0)TextAt(g,failed?"Cannot read quests":"No matches",
                new(left.Left+P(12),left.Top+P(45),left.Width-P(24),P(40)),14,AtlasSoft);
            var q=Selected;
            string state=aggregate?"TRACKED ITEMS":q==null?"":
                q.State==QuestState.Done?"COMPLETED":q.State==QuestState.Tracking?"TRACKING":"UNCONFIRMED";
            TextAt(g,state,new(columns.Left,right.Top+P(7),columns.Width,P(29)),13,AtlasGold,true);
            string title=aggregate?"All active quests":q?.Name??"Select a quest";
            TextAt(g,title,new(columns.Left,right.Top+P(45),columns.Width,P(28)),18,AtlasPaper,true);
            string source=aggregate?"Combined quantities":q==null?"":q.Id==null?"Custom":
                KindName(q)+"  ·  "+(q.Locked?"Manual":q.Observed is DateTime time?
                "Scanned "+time.ToLocalTime().ToString("g"):"Not scanned");
            TextAt(g,source,new(columns.Left,right.Top+P(72),columns.Width,P(20)),13,AtlasSoft);
            if(needs.Length>0 || Guide==null){
            g.DrawLine(rule,right.Left,columns.Top,right.Right,columns.Top);
            TextAt(g,"ITEM",columns,12,AtlasSoft,true);
            Amounts(g,columns.Top,columns.Height,"NEED","OWNED","LEFT",AtlasGold);
            if(needs.Length==0)TextAt(g,"No item requirements listed",
                new(columns.Left,columns.Bottom+P(8),columns.Width,P(34)),14,AtlasSoft);
            }
            string note=owner.questRoot==CharacterRoot?owner.questNotice:null;
            if(needs.Any(n=>n.Partial))note="Partial stash scan · Only confirmed items count. The missing quantity is an upper bound.";
            if(!setup.QuestTracking)note="Automatic quest tracking is off. Enable it in Settings → Quests.";
            TextAt(g,note??"Open J and scroll each tab to sync quests. F5 rescans.",
                new(left.Left,left.Bottom+P(5),header.Width,P(26)),13,AtlasSoft);
        }
    }
}
