// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    static bool UntrackGoal(string file,QuestGoal selected,DateTime expected){
        if(File.GetLastWriteTimeUtc(file)!=expected)return false;
        var rows=ReadGoals(file);
        int index=rows.FindIndex(q=>q.Id==selected.Id && q.Name==selected.Name);
        if(index<0 || rows[index].State!=QuestState.Tracking ||
            rows.Count(q=>q.Id==selected.Id && q.Name==selected.Name)!=1)return false;
        rows[index]=rows[index] with {State=QuestState.Available,Locked=true,Observed=null};
        if(File.GetLastWriteTimeUtc(file)!=expected)return false;
        UserData.SaveJson(file,rows);
        return true;
    }
    void OpenQuestHelper(){
        if(!QuestTrackingActive || gameWindow==0 || GetForegroundWindow()!=gameWindow || !HungerFocused(gameWindow))return;
        var area=ReminderGameArea();
        if(area.Width<640 || area.Height<400)return;
        ForgetJournal();
        nextQuestProbe=0;
        questLayer?.Clear();
        storageMarks?.Hide();
        ListenForWheel(false);
        var helper=new QuestHelper(()=>{questHints=null;ForgetJournal();});
        helper.Open(CharacterRoot,area);
        OpenBook(null,null,helper);
    }

    static void PreviewQuestHelper(string path,string[] ids,int selected=0,int page=0,float scale=1f){
        using var panel=new QuestHelper();
        var rows=StoryGoals().ToDictionary(q=>q.Id);
        panel.Sample(ids.Select(id=>rows[id]).ToArray(),selected,page,scale,path);
    }

    sealed class QuestHelper:UserControl {
        const int Rows=8,DetailHeight=398;
        readonly RouteView.Inset preview=new();
        static readonly Color Ink=Color.FromArgb(26,24,21),Rule=Color.FromArgb(83,73,56),
            Tile=Color.FromArgb(39,36,31),GoldTile=Color.FromArgb(64,51,32);
        readonly List<(Rectangle box,Action click)> buttons=new();
        QuestGoal[] goals=[];
        int selected,page,pages;
        string profile;
        DateTime? stamp;
        bool failed;
        RouteView map;
        readonly Action changed;
        string notice;
        public Action Dismiss;
        public Rectangle WindowBounds {get;private set;}
        public QuestHelper(Action changed=null){
            this.changed=changed;
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Ink;
            DoubleBuffered=ResizeRedraw=true;
        }
        public void Open(string root,Rectangle area){
            profile=root;
            const int height=610;
            float z=Math.Min(Math.Max(DeviceDpi/96f,area.Height/1080f),Math.Min(area.Width/860f,area.Height/(height+40f)));
            int w=(int)Math.Round(820*z),h=(int)Math.Round(height*z);
            WindowBounds=new Rectangle(area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
            Reload();
        }
        bool CanInteract=>profile==CharacterRoot && FindForm() is RecipeBook {OwnsKeyboard:true};
        void CloseMap(){
            map?.Dispose();
            map=null;
            if(Visible)Focus();
            Invalidate();
        }
        void OpenMap(string id){
            map=QuestMap(id,CloseMap,Dismiss);
            Controls.Add(map);
            map.BringToFront();
            map.Focus();
        }
        void Untrack(QuestGoal goal){
            if(!CanInteract || stamp==null || selected>=goals.Length || goals[selected]!=goal)return;
            notice="Try again";
            try{
                if(UntrackGoal(Path.Combine(profile,"quests.json"),goal,stamp.Value)){
                    changed?.Invoke();
                    notice="Untracked";
                }
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException){
                notice="Could not save";
            }
            stamp=null;
            Reload();Invalidate();
        }
        void Reload(){
            string file=Path.Combine(profile,"quests.json");
            var prior=goals.ElementAtOrDefault(selected);
            try{
                var changed=File.GetLastWriteTimeUtc(file);
                if(stamp==changed && !failed)return;
                goals=ReadGoals(file).Where(q=>q.State==QuestState.Tracking).ToArray();
                stamp=changed;
                failed=false;
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException){
                if(failed)return;
                goals=[];
                failed=true;
            }
            int index=Array.FindIndex(goals,q=>prior!=null && q.Id==prior.Id && q.Name==prior.Name);
            if(index<0){CloseMap();page=0;index=Math.Min(selected,goals.Length-1);}
            selected=Math.Max(index,0);
            buttons.Clear();
            Invalidate();
        }
        public void Sample(QuestGoal[] rows,int index,int detail,float scale,string path){
            goals=rows;
            selected=index;
            page=detail;
            ClientSize=new((int)(820*scale),(int)(610*scale));
            using var image=new Bitmap(Width,Height);
            using(var g=Graphics.FromImage(image))Draw(g);
            image.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
        Rectangle previewBounds;
        bool previewHot;
        void HoverPreview(bool hot){
            if(previewHot==hot)return;
            previewHot=hot;
            if(!previewBounds.IsEmpty)Invalidate(previewBounds);
        }
        protected override void OnMouseLeave(EventArgs e){
            HoverPreview(false);
            base.OnMouseLeave(e);
        }
        Action Hit(Point p)=>buttons.FirstOrDefault(b=>b.box.Contains(p)).click;
        protected override void OnMouseMove(MouseEventArgs e){
            HoverPreview(previewBounds.Contains(e.Location));
            Cursor=Hit(e.Location)==null?Cursors.Default:Cursors.Hand;
            base.OnMouseMove(e);
        }
        protected override void OnMouseClick(MouseEventArgs e){
            if(e.Button==MouseButtons.Left && map==null && CanInteract)Hit(e.Location)?.Invoke();
            base.OnMouseClick(e);
        }
        void Pick(int index){
            notice=null;
            selected=index;
            page=0;
            Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            if(map!=null || pages==0 || goals.Length==0 || !CanInteract)return;
            int delta=-Math.Sign(e.Delta);
            if(e.X<P(312))Pick(Math.Clamp(selected+delta,0,goals.Length-1));
            else{page=Math.Clamp(page+delta,0,pages-1);Invalidate();}
        }
        int P(int n)=>(int)Math.Round(n*ClientSize.Width/820d);
        Rectangle R(int x,int y,int w,int h)=>new(P(x),P(y),P(w),P(h));
        protected override void OnPaint(PaintEventArgs e){
            if(map==null)Draw(e.Graphics);
        }
        void Draw(Graphics g){
            previewBounds=Rectangle.Empty;
            buttons.Clear();
            g.Clear(Ink);
            using var edge=new Pen(Rule);
            g.DrawRectangle(edge,0,0,Width-1,Height-1);
            g.DrawLine(edge,P(1),P(58),P(819),P(58));
            void Label(string value,int x,int y,int w,int h,int size,Color color,bool bold=false,bool center=false)=>
                DashText(g,value,R(x,y,w,h),P(size),color,bold,center);
            void Button(string caption,int x,int y,int w,Action action,bool accent=false){
                var r=R(x,y,w,34);
                DashBox(g,r,accent?AtlasGold:Tile,accent?AtlasGold:Rule);
                DashText(g,caption,r,P(16),accent?Ink:AtlasPaper,true,true);
                buttons.Add((r,action));
            }
            void Pager(int x,int width,int at,int total,Action prev,Action next){
                if(total<=1)return;
                if(at>0)Button("‹",x,558,42,prev);
                Label($"{at+1} / {total}",x+43,558,width-86,34,15,AtlasSoft,false,true);
                if(at+1<total)Button("›",x+width-42,558,42,next);
            }
            Button("×",14,12,36,Dismiss);
            Label("HUNGER Buddy",64,0,162,58,18,AtlasGold,true);
            Label("Quests"+"  "+goals.Length,228,0,105,58,16,AtlasPaper,true);
            PaintMark(g,R(346,18,12,22),true);
            Label("Regular",367,0,100,58,14,AtlasSoft);
            PaintMark(g,R(469,18,17,22),true,true);
            Label("Daily",495,0,100,58,14,AtlasSoft);
            if(notice!=null)Label(notice,550,0,126,58,13,AtlasGold,true,true);
            Button("Esc   Close",680,12,122,Dismiss);
            if(goals.Length==0){
                Label(failed?"Could not read quests":"No tracked quests yet",32,174,756,52,24,AtlasGold,true,true);
                if(!failed){
                    Label("Close with F4, press J and scroll slowly through each tab.",32,239,756,36,18,AtlasPaper,false,true);
                    Label("You can also select Track in Buddy’s Quests tab.",32,279,756,36,16,AtlasSoft,false,true);
                }
                return;
            }
            g.DrawLine(edge,P(312),P(58),P(312),Height-1);
            int start=selected/Rows*Rows;
            for(int i=start;i<Math.Min(start+Rows,goals.Length);i++){
                int index=i,y=73+(i-start)*53;
                var r=R(14,y,284,49);
                bool active=i==selected;
                var q=goals[i];
                var def=questIds.Value.GetValueOrDefault(q.Id??"");
                bool daily=def?.Kind=="daily";
                DashBox(g,r,active?GoldTile:Tile,active?AtlasGold:Rule);
                PaintMark(g,R(daily?25:28,y+13,daily?18:12,23),true,daily);
                Label(def==null?q.Name:QuestTitle(def),53,y+2,235,25,15,active?AtlasGold:AtlasPaper,true);
                Label(def==null?"Custom":QuestNpc(def.Giver),53,y+25,235,21,13,AtlasSoft);
                buttons.Add((r,()=>Pick(index)));
            }
            Pager(14,284,start/Rows,(goals.Length+Rows-1)/Rows,()=>Pick(start-Rows),()=>Pick(start+Rows));
            var goal=goals[selected];
            string id=goal.Id??"";
            Label(goal.Name,334,69,466,40,19,AtlasPaper,true);
            var lines=new List<(int height,Action<int> draw)>();
            void Heading(string text)=>lines.Add((30,y=>Label(text,334,y+4,466,26,14,AtlasGold,true)));
            using var font=PanelFont(g,P(16));
            void Paragraph(string text){
                const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
                while(text.Length>0){
                    int lo=1,hi=Math.Min(128,text.Length);
                    while(lo<hi){
                        int n=(lo+hi+1)/2;
                        if(TextRenderer.MeasureText(g,text[..n],font,Size.Empty,flags).Width<=P(462))lo=n;
                        else hi=n-1;
                    }
                    int space=text.LastIndexOf(' ',lo-1);
                    if(lo<text.Length && text[lo]!=' ' && space>lo/2)lo=space;
                    string part=text[..lo];
                    lines.Add((24,y=>Label(part,334,y,466,24,16,AtlasPaper)));
                    text=text[lo..].TrimStart();
                }
            }
            var guide=guides.GetValueOrDefault(id);
            Heading("OBJECTIVE");
            Paragraph(guide?.Objective??"Check your journal (J) for the objective.");
            if(HasQuestMap(id)){
                lines.Add((120,y=>{
                    var box=R(334,y+9,466,105);
                    previewBounds=box;
                    previewHot=Visible && box.Contains(PointToClient(Cursor.Position));
                    preview.Draw(this,g,box,id,P(14),previewHot);
                    buttons.Add((box,()=>OpenMap(id)));
                }));
            }
            if(goal.Items.Count>0){
                Heading("ITEMS NEEDED");
                foreach(var (name,count) in goal.Items)Paragraph(QuestItem(name)+"  × "+count);
            }
            if(guide!=null){
                Heading("REWARDS");
                var prizes=new RewardRows(guide,P(466),P(14));
                for(int i=0;i<prizes.Count;i++){
                    int row=i,h=i==0?32:44;
                    lines.Add((h,y=>prizes.Draw(g,R(334,y,466,h),row)));
                }
            }
            var starts=new List<int>{0};
            int used=0;
            for(int i=0;i<lines.Count;i++){
                int required=lines[i].height;
                if(required==30 && i+1<lines.Count)required+=lines[i+1].height;
                if(used+required>DetailHeight){starts.Add(i);used=0;}
                used+=lines[i].height;
            }
            pages=starts.Count;
            page=Math.Clamp(page,0,pages-1);
            int top=111;
            for(int i=starts[page];i<(page+1<pages?starts[page+1]:lines.Count);i++){
                lines[i].draw(top);
                top+=lines[i].height;
            }
            g.DrawLine(edge,P(328),P(522),P(804),P(522));
            Label("J   Sync quests   ·   Open the hourglass tab for dailies",334,525,468,29,14,AtlasSoft);
            Button("Untrack",334,558,pages>1?260:466,()=>Untrack(goal));
            Pager(620,182,page,pages,()=>{page--;Invalidate();},()=>{page++;Invalidate();});
        }
    }
}
