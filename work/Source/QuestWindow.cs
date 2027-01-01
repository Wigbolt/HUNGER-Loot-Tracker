// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    void OpenQuests(int initial){
        if(NeedsCharacter)return;
        string path=Path.Combine(CharacterRoot,"quests.json");
        questDialog=true;
        ForgetJournal();
        try{
            using var window=QuestWindow(ReadGoals(path),path,initial);
            window.ShowDialog(this);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException){
            System.Windows.Forms.MessageBox.Show(this,"Could not read the quest list. Your file was preserved.");
        }finally{questDialog=false;questHints=null;}
    }

    Form QuestWindow(List<QuestGoal> goals,string path,int initial=-1){
        var form=new Form{Text="Quests"+(ActiveCharacterName.Length>0?"  ·  "+ActiveCharacterName:""),BackColor=AtlasInk,ForeColor=AtlasPaper,
            StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.None,
            ClientSize=new Size(960,620),MinimumSize=new Size(700,500),Font=new Font("Segoe UI",15,GraphicsUnit.Pixel)};
        var dialogFont=form.Font;
        form.Disposed+=(_,_)=>dialogFont.Dispose();
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=2,RowCount=7};
        body.ColumnStyles.Add(new(SizeType.Percent,40));
        body.ColumnStyles.Add(new(SizeType.Percent,60));
        foreach(int px in new[]{42,0,45,46,40,78,28})body.RowStyles.Add(px==0?new(SizeType.Percent,100):new(SizeType.Absolute,px));
        form.Controls.Add(body);
        var quests=new ListBox{IntegralHeight=false,HorizontalScrollbar=false,BorderStyle=BorderStyle.None};
        var needs=new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,BorderStyle=BorderStyle.None,
            HeaderStyle=ColumnHeaderStyle.Nonclickable};
        foreach(string label in new[]{"Item","Need","Seen","Missing"})needs.Columns.Add(label);
        needs.OwnerDraw=true;
        needs.DrawColumnHeader+=(_,e)=>{
            using var brush=new SolidBrush(DashBorder);
            e.Graphics.FillRectangle(brush,e.Bounds);
            DashText(e.Graphics,e.Header.Text,Rectangle.Inflate(e.Bounds,-4,0),14,AtlasPaper,true,e.ColumnIndex!=0);
        };
        needs.DrawItem+=(_,e)=>e.DrawDefault=true;
        needs.DrawSubItem+=(_,e)=>e.DrawDefault=true;
        quests.DrawMode=DrawMode.OwnerDrawFixed;
        quests.ItemHeight=26;
        quests.DrawItem+=(_,e)=>{
            if(e.Index<0)return;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using var fill=new SolidBrush(selected?Color.FromArgb(65,55,40):DashPanel);
            e.Graphics.FillRectangle(fill,e.Bounds);
            var row=quests.Items[e.Index].ToString();
            DashText(e.Graphics,row,Rectangle.Inflate(e.Bounds,-4,0),14,selected?AtlasGold:row.StartsWith("✓")?SuccessInk:AtlasPaper,selected);
        };
        form.Shown+=(_,_)=>ResizeColumns();
        needs.Resize+=(_,_)=>ResizeColumns();
        void ResizeColumns(){
            for(int i=1;i<4;i++){needs.Columns[i].Width=70;needs.Columns[i].TextAlign=HorizontalAlignment.Center;}
            needs.Columns[0].Width=Math.Max(94,needs.ClientSize.Width-232);
        }
        var newGoal=new TextBox{PlaceholderText="New quest or goal",MaxLength=70};
        var item=new ComboBox{DropDownStyle=ComboBoxStyle.DropDown,AutoCompleteMode=AutoCompleteMode.SuggestAppend,
            AutoCompleteSource=AutoCompleteSource.ListItems,MaxDropDownItems=12};
        var catalog=products.Select(p=>p.name).Distinct().OrderBy(QuestItem).ToArray();
        var repeated=catalog.GroupBy(QuestItem).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        string Display(string key)=>repeated.Contains(QuestItem(key))?QuestItem(key)+"  ·  "+key:QuestItem(key);
        item.Items.AddRange(catalog.Select(Display).ToArray());
        var amount=new NumericUpDown{Minimum=1,Maximum=9999,Value=1};
        var all=new CheckBox{Text="All tracked quests",AutoSize=true};
        item.AccessibleName="Choose an item";
        amount.AccessibleName="Required quantity";
        var summary=new Label{TextAlign=ContentAlignment.MiddleLeft,ForeColor=AtlasGold};
        var status=new Label{TextAlign=ContentAlignment.MiddleLeft,ForeColor=AtlasSoft};
        Button Action(string text,Action click){
            var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,ForeColor=AtlasGold,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderColor=DashBorder;
            b.Click+=(_,_)=>click();
            return b;
        }
        void Place(Control parent,Control c,int col,int row){
            c.Dock=DockStyle.Fill;
            if(c is not TableLayoutPanel and not Label and not CheckBox){c.BackColor=DashPanel;if(c is not Button)c.ForeColor=AtlasPaper;}
            ((TableLayoutPanel)parent).Controls.Add(c,col,row);
        }
        void Row(int col,int row,int[] widths,params Control[] controls){
            var line=new TableLayoutPanel{ColumnCount=controls.Length,RowCount=1,Margin=Padding.Empty};
            Place(body,line,col,row);
            for(int i=0;i<controls.Length;i++){
                line.ColumnStyles.Add(widths[i]==0?new(SizeType.Percent,100):new(SizeType.Absolute,widths[i]));
                Place(line,controls[i],i,0);
            }
        }
        var defs=questDefinitions.Value.ToDictionary(q=>q.Id);
        var visible=new List<int>();
        var search=new TextBox{PlaceholderText="Search quests or NPC"};
        var filter=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
        filter.Items.AddRange(new[]{"All","Active","Done","Unknown",
            "Story","Daily","Weekly","Monthly","Custom"});
        filter.SelectedIndex=0;
        int SelectedIndex()=>quests.SelectedIndex<0?-1:visible[quests.SelectedIndex];
        QuestGoal Selected()=>goals[SelectedIndex()];
        Button auto=null,track=null,done=null,set=null,remove=null;
        Label source=null;
        auto=Action("Resume auto",()=>Change(Selected() with {Locked=false,Observed=null}));
        string Kind(QuestDef d)=>filter.Items[Array.IndexOf(new[]{"story","daily","weekly","monthly"},d.Kind)+4].ToString();
        bool Include(QuestGoal q){
            var def=defs.GetValueOrDefault(q.Id??"");
            string text=search.Text.Trim();
            if(!q.Name.Contains(text,StringComparison.OrdinalIgnoreCase) &&
                !(def?.English.Contains(text,StringComparison.OrdinalIgnoreCase)??false))return false;
            return filter.SelectedIndex switch {
                1=>q.State==QuestState.Tracking,2=>q.State==QuestState.Done,3=>q.State==QuestState.Available,
                >=4 and <=7=>def!=null && Kind(def)==filter.Text,8=>def==null,_=>true};
        }
        track=Action("",()=>Change(Selected() with {Locked=true,Observed=null,State=Selected().State==QuestState.Tracking?QuestState.Available:QuestState.Tracking}));
        done=Action("",()=>Change(Selected() with {Locked=true,Observed=null,State=Selected().State==QuestState.Done?QuestState.Available:QuestState.Done}));
        var add=Action("Add",()=>{
            string title=newGoal.Text.Trim();
            if(title.Length==0){newGoal.Focus();return;}
            int existing=goals.FindIndex(q=>q.Name.Equals(title,StringComparison.OrdinalIgnoreCase));
            if(existing>=0){search.Clear();filter.SelectedIndex=0;Fill(existing);all.Checked=false;return;}
            if(Change(new(title,new(),QuestState.Tracking),true))newGoal.Clear();
        });
        set=Action("Set qty",()=>{
            string typed=item.Text.Trim();
            var matches=catalog.Where(k=>Display(k)==typed || k.Equals(typed,StringComparison.OrdinalIgnoreCase) || QuestItem(k)==typed).ToArray();
            if(matches.Length!=1){
                System.Windows.Forms.MessageBox.Show(form,"Choose one item from the list.");return;
            }
            Change(Selected() with {Items=new(Selected().Items){[matches[0]]=(int)amount.Value}});
        });
        remove=Action("Remove item",()=>{
            if(needs.SelectedItems.Count==0)return;
            var items=new Dictionary<string,int>(Selected().Items);
            items.Remove((string)needs.SelectedItems[0].Tag);
            Change(Selected() with {Items=items});
        });
        Place(body,summary,0,0);
        Place(body,all,1,0);
        Place(body,quests,0,1);
        Place(body,needs,1,1);
        Row(0,2,[0,0],track,done);
        Row(0,3,[0,72],newGoal,add);
        Row(1,2,[0,74,90],item,amount,set);
        Row(1,3,[0,125],new Label{Text="Select an item to edit its quantity",TextAlign=ContentAlignment.MiddleLeft},remove);
        Row(0,4,[0,100],search,filter);
        source=new Label{TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
        Row(1,4,[0,124],source,auto);
        Place(body,status,0,5);
        body.SetColumnSpan(status,2);
        var daily=new LinkLabel{TextAlign=ContentAlignment.MiddleLeft,LinkColor=AtlasGold,ActiveLinkColor=AtlasPaper,
            LinkBehavior=LinkBehavior.HoverUnderline,UseMnemonic=false,LinkArea=new LinkArea(0,0),
            Text="Dailies · local list"+"  "+LocalDailies().Length};
        Place(body,daily,0,6);
        body.SetColumnSpan(daily,2);


        bool Change(QuestGoal goal,bool create=false){
            var next=goals.ToList();
            int index=create?next.Count:SelectedIndex();
            if(create)next.Add(goal);else next[index]=goal;
            try{UserData.SaveJson(path,next);}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                System.Windows.Forms.MessageBox.Show(form,"Save failed. No changes were made.");return false;
            }
            goals=next;
            if(create){search.Clear();filter.SelectedIndex=0;}
            Fill(index);
            if(create)all.Checked=false;
            return true;
        }
        void Fill(int index){
            quests.BeginUpdate();
            quests.Items.Clear();
            visible.Clear();
            for(int i=0;i<goals.Count;i++){
                var q=goals[i];
                if(!Include(q))continue;
                visible.Add(i);
                quests.Items.Add((q.State switch {QuestState.Tracking=>"◆  ",QuestState.Done=>"✓  ",_=>"○  "})+q.Name);
            }
            if(visible.Count>0)quests.SelectedIndex=Math.Max(0,visible.IndexOf(index));
            RefreshNeeds();
            quests.EndUpdate();
        }
        void RefreshNeeds(){
            bool has=SelectedIndex()>=0;
            track.Enabled=done.Enabled=has;
            var q=has?Selected():new QuestGoal("",new());
            var d=defs.GetValueOrDefault(q.Id??"");
            auto.Enabled=d!=null && q.Locked;
            source.Text=!has?"No matches":d==null?"Custom goal":Kind(d)+"  ·  "+
                (q.Locked?"Manual":q.Observed is DateTime time?"Seen "+time.ToLocalTime().ToString("g"):"Not scanned");
            var active=goals.Where(x=>x.State==QuestState.Tracking).ToArray();
            var rows=QuestNeeds(all.Checked?active:[q],storage,weaponStorage);
            int finished=goals.Count(x=>x.State==QuestState.Done);
            summary.Text=$"{active.Length} active   ·   {finished} done   ·   {goals.Count} total";
            if(all.Checked)summary.Text=$"Tracked {active.Length}   ·   Need {rows.Count(n=>n.Missing>0)} types";
            track.Text=q.State==QuestState.Tracking?"Untrack":"Track";
            done.Text=q.State==QuestState.Done?"Reopen":"Complete";
            item.Enabled=amount.Enabled=set.Enabled=has && !all.Checked;
            remove.Enabled=false;
            needs.BeginUpdate();
            needs.Items.Clear();
            foreach(var n in rows){
                string missing=n.Missing==0?"✓":(n.Partial?"≤ ":"")+n.Missing;
                needs.Items.Add(new ListViewItem(new[]{QuestItem(n.Item),n.Required.ToString(),n.Seen.ToString(),missing}){
                    Tag=n.Item,ForeColor=n.Missing==0?SuccessInk:AtlasPaper});
            }
            needs.EndUpdate();
            ResizeColumns();
            string Stamp(Storage s)=>s.Seen==default?"—":s.Seen.ToString("g");
            status.Text="General"+" "+Stamp(storage)+"    ·    "+"Weapons"+" "+Stamp(weaponStorage)+
                Environment.NewLine+(rows.Any(n=>n.Partial)?"Partial scan. Only confirmed stacks count. Missing is an upper bound.":
                "Confirmed stash counts")+Environment.NewLine+
                (questNotice??"Open J and scroll each tab to sync. F5 rescans. Manual changes stay locked.");
        }
        needs.SelectedIndexChanged+=(_,_)=>{
            remove.Enabled=!all.Checked && needs.SelectedItems.Count!=0;
            if(!remove.Enabled || SelectedIndex()<0)return;
            string key=(string)needs.SelectedItems[0].Tag;
            item.Text=Display(key);
            amount.Value=Selected().Items[key];
        };
        search.TextChanged+=(_,_)=>Fill(SelectedIndex());
        filter.SelectedIndexChanged+=(_,_)=>Fill(SelectedIndex());
        quests.SelectedIndexChanged+=(_,_)=>RefreshNeeds();
        all.CheckedChanged+=(_,_)=>RefreshNeeds();
        // A stash scan may finish while this dialog is open.
        var general=storage;
        var weapons=weaponStorage;
        var refresh=new System.Windows.Forms.Timer{Interval=750};
        refresh.Tick+=(_,_)=>{
            if(general==storage && weapons==weaponStorage)return;
            general=storage;
            weapons=weaponStorage;
            RefreshNeeds();
        };
        form.Shown+=(_,_)=>refresh.Start();
        form.Disposed+=(_,_)=>refresh.Dispose();
        Fill(initial>=0 && initial<goals.Count?initial:Math.Max(0,goals.FindIndex(q=>q.State==QuestState.Tracking)));
        return form;
    }
}
