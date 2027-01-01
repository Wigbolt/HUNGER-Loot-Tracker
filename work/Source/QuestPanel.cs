// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    const int QuestPage=7;
    QuestPanel atlasQuests;
    void LayoutQuests(Rectangle bounds){
        if(page!=QuestPage || NeedsCharacter){atlasQuests?.Hide();return;}
        if(atlasQuests==null){
            atlasQuests=new QuestPanel(this){Visible=false};
            Controls.Add(atlasQuests);
        }
        atlasQuests.Bounds=bounds;
        atlasQuests.Show();
        atlasQuests.BringToFront();
        atlasQuests.Sync();
    }

    sealed partial class QuestPanel:UserControl {
        static readonly Color Ink=Color.FromArgb(37,36,34),PanelInk=Color.FromArgb(33,31,28),
            Rule=Color.FromArgb(75,66,54),SelectedInk=Color.FromArgb(57,47,34);
        readonly Loot owner;
        Control route;
        void CloseRoute(){
            if(route==null)return;
            route.Dispose();
            route=null;
            foreach(Control c in Controls)c.Enabled=true;
            Arrange();
            Sync(true);
        }
        readonly ShopOffersPanel.ShopList list=new("Quests"),items=new("Items needed");
        readonly RaidScroll leftBar=ShopOffersPanel.CreateScrollBar("Scroll quests"),
            rightBar=ShopOffersPanel.CreateScrollBar("Scroll items");
        readonly TextBox search=new(){BorderStyle=BorderStyle.None,ForeColor=AtlasPaper,BackColor=PanelInk,
            PlaceholderText="Search quests or items",AccessibleName="Search quests or items"};
        readonly Label prompt=new(){Text="Search quests or items",ForeColor=AtlasSoft,
            BackColor=PanelInk,TextAlign=ContentAlignment.MiddleLeft,Cursor=Cursors.IBeam,AutoEllipsis=true};
        readonly LinkLabel daily=new(){TextAlign=ContentAlignment.MiddleLeft,LinkColor=AtlasGold,ActiveLinkColor=AtlasPaper,
            LinkBehavior=LinkBehavior.HoverUnderline,AutoEllipsis=true,UseMnemonic=false,LinkArea=new LinkArea(0,0)};
        readonly Timer timer=new(){Interval=750};
        readonly Button[] tabs=new Button[4],types=new Button[3];
        readonly Button category,edit,track,done,auto,combined;
        readonly ContextMenuStrip menu=new(){ShowImageMargin=false,BackColor=PanelInk,ForeColor=AtlasPaper};
        readonly string[] kinds=["","story","daily","weekly","monthly","custom"];
        readonly string[] labels=["All types","Story","Daily","Weekly","Monthly","Custom"];
        readonly List<int> visible=new();
        List<QuestGoal> goals=new();
        QuestNeed[] needs=[];
        int filter,kind;
        bool aggregate,binding,failed,checking;
        DateTime catalogRetry;
        string path,lastNotice;
        DateTime stamp;
        Storage general,weapons;
        int Current=>list.SelectedIndex>=0 && list.SelectedIndex<visible.Count?visible[list.SelectedIndex]:-1;
        QuestGoal Selected=>Current<0?null:goals[Current];
        string Kind(QuestGoal q)=>questIds.Value.GetValueOrDefault(q.Id??"")?.Kind??"custom";
        string KindName(QuestGoal q)=>labels[Math.Max(0,Array.IndexOf(kinds,Kind(q)))];
        public QuestPanel(Loot owner){
            this.owner=owner;
            AutoScaleMode=AutoScaleMode.None;
            DoubleBuffered=true;
            BackColor=Ink;
            Button Add(string text,Action action){
                var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,UseMnemonic=false,Cursor=Cursors.Hand,
                    ForeColor=AtlasPaper,BackColor=PanelInk,AutoEllipsis=true,Padding=Padding.Empty};
                b.FlatAppearance.BorderColor=Rule;
                b.FlatAppearance.MouseOverBackColor=SelectedInk;
                b.Click+=(_,_)=>action();
                Controls.Add(b);
                return b;
            }
            mapButton.Click+=(_,_)=>{
                if(!HasQuestMap(Selected?.Id))return;
                route=QuestMap(Selected.Id,CloseRoute);
                foreach(Control c in Controls)c.Enabled=false;
                Controls.Add(route);
                route.BringToFront();
            };
            brief.Controls.AddRange([mapButton,objectiveHeading,instructions,rewardHeading,rewards]);
            Controls.AddRange([prompt,search,list,items,leftBar,rightBar,daily,brief]);
            prompt.Click+=(_,_)=>search.Focus();
            search.GotFocus+=(_,_)=>prompt.Hide();
            search.LostFocus+=(_,_)=>prompt.Visible=search.TextLength==0;
            for(int i=0;i<tabs.Length;i++){
                int n=i;
                tabs[i]=Add("",()=>{filter=n;Fill(Current);});
            }
            for(int i=0;i<types.Length;i++){
                int n=i;
                types[i]=Add(labels[i],()=>{kind=n;Fill(Current);});
            }
            category=Add("",()=>menu.Show(category,0,category.Height));
            for(int i=types.Length;i<labels.Length;i++){
                int n=i;
                menu.Items.Add(labels[i],null,(_,_)=>{kind=n;Fill(Current);});
            }
            edit=Add("Edit quests",()=>{
                if(!CurrentProfile())return;
                owner.OpenQuests(Current);
                Sync(true);
            });
            track=Add("",()=>Change(q=>q with {Locked=true,Observed=null,State=q.State==QuestState.Tracking?QuestState.Available:QuestState.Tracking}));
            done=Add("",()=>Change(q=>q with {Locked=true,Observed=null,State=q.State==QuestState.Done?QuestState.Available:QuestState.Done}));
            auto=Add("Resume auto",()=>Change(q=>q with {Locked=false,Observed=null}));
            combined=Add("",()=>{aggregate=!aggregate;RefreshItems();});
            search.TextChanged+=(_,_)=>{prompt.Visible=!search.Focused && search.TextLength==0;if(!binding)Fill(Current);};
            list.DrawItem+=DrawQuest;
            items.DrawItem+=DrawNeed;
            list.SelectedIndexChanged+=(_,_)=>{if(!binding)RefreshItems();};
            leftBar.scroll=list.ScrollTo;
            rightBar.scroll=items.ScrollTo;
            list.Scrolled=()=>ShopOffersPanel.BindScrollBar(list,leftBar);
            items.Scrolled=()=>ShopOffersPanel.BindScrollBar(items,rightBar);
            timer.Tick+=(_,_)=>Sync();
            VisibleChanged+=(_,_)=>{timer.Enabled=Visible;if(!Visible && !Disposing)CloseRoute();};
            Resize+=(_,_)=>Arrange();
            DpiChangedAfterParent+=(_,_)=>Arrange();
            daily.LinkClicked+=(_,_)=>{
                if(daily.Tag is string details)System.Windows.Forms.MessageBox.Show(this,details,"HUNGER Companion");
            };
            daily.Text="Dailies · local list"+"  "+LocalDailies().Length;
        }
        public async void CheckCatalog(){
            if(!setup.QuestTracking || checking || IsDisposed || DateTime.UtcNow<catalogRetry)return;
            checking=true;
            try{await DailyFeedback(this,daily);}
            finally{checking=false;catalogRetry=DateTime.UtcNow.AddMinutes(15);}
        }
        bool CurrentProfile()=>!NeedsProfile && path==Path.Combine(CharacterRoot,"quests.json");
        bool NeedsProfile=>owner.NeedsCharacter || owner.questDialog;
        public void Sync(bool force=false){
            if(NeedsProfile)return;
            string file=Path.Combine(CharacterRoot,"quests.json");
            bool switched=path!=file;
            if(route!=null){if(switched)CloseRoute();return;}
            DateTime changed=File.GetLastWriteTimeUtc(file);
            if(!force && !switched && changed==stamp && !failed){
                if(general!=owner.storage || weapons!=owner.weaponStorage)RefreshItems();
                if(lastNotice!=owner.questNotice){lastNotice=owner.questNotice;Invalidate();}
                return;
            }
            int index=switched?-1:Current;
            if(switched){
                path=file;filter=kind=0;aggregate=false;
                binding=true;search.Clear();binding=false;
            }
            try{
                goals=ReadGoals(file);
                failed=false;stamp=changed;
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException){
                failed=true;goals=[];
            }
            if(index<0)index=goals.FindIndex(q=>q.State==QuestState.Tracking);
            Fill(index);
        }
        void Change(Func<QuestGoal,QuestGoal> update){
            if(!CurrentProfile() || failed || Selected==null)return;
            int index=Current;
            if(File.GetLastWriteTimeUtc(path)!=stamp){Sync(true);return;}
            var next=goals.ToList();
            next[index]=update(Selected);
            try{UserData.SaveJson(path,next);}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                System.Windows.Forms.MessageBox.Show(this,"Could not save your changes.");return;
            }
            owner.questHints=null;
            Sync(true);
        }
        void Fill(int index){
            binding=true;
            string needle=search.Text.Trim();
            visible.Clear();
            list.BeginUpdate();list.Items.Clear();
            int total=0,active=0,finished=0;
            for(int i=0;i<goals.Count;i++){
                var q=goals[i];
                if(kind!=0 && Kind(q)!=kinds[kind])continue;
                bool Has(string s)=>s.Contains(needle,StringComparison.OrdinalIgnoreCase);
                var def=questIds.Value.GetValueOrDefault(q.Id??"");
                if(!Has(q.Name) && (def==null || !Has(def.English) && !Has(def.Giver)) && !q.Items.Keys.Any(k=>Has(QuestItem(k)) || Has(k)))continue;
                total++;
                if(q.State==QuestState.Tracking)active++;
                if(q.State==QuestState.Done)finished++;
                if(filter==1 && q.State!=QuestState.Tracking || filter==2 && q.State!=QuestState.Done ||
                    filter==3 && q.State!=QuestState.Available)continue;
                visible.Add(i);list.Items.Add(q.Name);
            }
            if(visible.Count>0)list.SelectedIndex=Math.Max(0,visible.IndexOf(index));
            list.EndUpdate();
            binding=false;
            string[] names=["All","Active","Done","Unknown"];
            int[] counts=[total,active,finished,total-active-finished];
            for(int i=0;i<4;i++){
                tabs[i].Text=names[i]+"  "+counts[i];
                tabs[i].ForeColor=i==filter?AtlasGold:AtlasSoft;
                tabs[i].BackColor=i==filter?SelectedInk:Ink;
                tabs[i].FlatAppearance.BorderColor=i==filter?AtlasGold:Rule;
            }
            category.Text=(kind>=types.Length?labels[kind]:"More")+"  ▾";
            foreach(var button in types.Append(category)){
                bool chosen=button==(kind<types.Length?types[kind]:category);
                button.ForeColor=chosen?PanelInk:AtlasPaper;
                button.BackColor=chosen?AtlasGold:PanelInk;
                button.FlatAppearance.BorderColor=chosen?AtlasGold:Rule;
                button.FlatAppearance.MouseOverBackColor=chosen?AtlasGold:SelectedInk;
            }
            RefreshItems();
        }
        void RefreshItems(){
            var q=Selected;
            general=owner.storage;weapons=owner.weaponStorage;
            needs=QuestNeeds(aggregate?goals.Where(x=>x.State==QuestState.Tracking):q==null?[]:[q],general,weapons);
            items.BeginUpdate();items.Items.Clear();
            foreach(var need in needs)items.Items.Add(QuestItem(need.Item));
            items.EndUpdate();
            edit.Enabled=!failed;
            track.Text=q?.State==QuestState.Tracking?"Stop tracking":"Track";
            done.Text=q?.State==QuestState.Done?"Reopen":"Complete";
            track.Visible=done.Visible=q!=null && !aggregate;
            auto.Visible=track.Visible && q is {Id:not null,Locked:true};
            combined.Text=aggregate?"Selected quest":"All active items";
            combined.ForeColor=track.ForeColor=AtlasGold;
            Arrange();Invalidate();
        }
        protected override void Dispose(bool disposing){
            if(disposing){timer.Dispose();menu.Dispose();face?.Dispose();}
            base.Dispose(disposing);
        }
    }
}
