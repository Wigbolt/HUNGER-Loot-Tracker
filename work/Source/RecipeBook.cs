// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Loot {
    const int RecipeKeyId=5;
    bool recipeKey,recipeKeyAttempted;
    RecipeBook recipeBook;
    static string RecipeShortcut="Crafting  F6";
    const int RecipeWidth=128;
    static Rectangle RecipeHit(Rectangle bar,float zoom){
        int width=(int)Math.Round(RecipeWidth*zoom);
        return new Rectangle(bar.Right-width,bar.Top,width,bar.Height);
    }
    bool BookAvailable=>HubTools && automatic.Checked && overlayEnabled && hud.locked && Enabled &&
        !ending && !busy && setup.BookEnabled && !displayDirty && recipeBook==null &&
        Catalog.Recipes.Values.Any(r=>!setup.Hidden.Contains(r.Job)) && gameWindow!=0 && GetForegroundWindow()==gameWindow &&
        hoverReason!="focus-lost";
    void SyncRecipeKey(){
        if(!BookAvailable){ReleaseRecipeKey();return;}
        if(recipeKeyAttempted)return;
        recipeKeyAttempted=true;
        recipeKey=RegisterHotKey(Handle,RecipeKeyId,0x4000,(uint)Keys.F6);
        RecipeShortcut=recipeKey?"Crafting  F6":"Crafting";
        if(!recipeKey)WriteLog("F6 unavailable for Chateau recipes");
    }
    void ReleaseRecipeKey(){
        if(recipeKey)UnregisterHotKey(Handle,RecipeKeyId);
        recipeKey=recipeKeyAttempted=false;
    }
    void OpenRecipeBook(){
        if(!BookAvailable || !HungerFocused(gameWindow) || Control.MouseButtons!=MouseButtons.None)return;
        OpenBook(hover.RecipeSource,null);
    }
    async void OpenBook(Product source,TradePanel panel,QuestHelper quests=null){
        string shortcut=quests!=null?" F4":panel==null?" F6":panel.StorageMode?" F8":" F7";
        var game=gameWindow;
        GetWindowThreadProcessId(game,out var pid);
        ReleaseRecipeKey();
        DismissPrices();
        CloseBuddyTools();
        hover.Clear();
        stashItem=lastHubItem=null;
        ShowActions(false);
        SyncOverlay(false);
        hubPerf.Stop();
        var book=new RecipeBook(source,trade:panel,owner:this,quests:quests);
        var veil=new BookShade();
        recipeBook=book;
        book.FormClosed+=delegate{
            bool restore=book.ReturnFocus && !IsDisposed && !Disposing;
            book.Owner=null;
            veil.Dispose();
            recipeBook=null;
            if(storageScan!=null)lastStorage=Environment.TickCount64;
            if(restore)ReturnToGame(game,pid);
            WriteLog("BOOK closed "+book.CloseReasonText+shortcut);
        };
        try{
            if(GetForegroundWindow()!=game){
                book.Dispose();
                veil.Dispose();
                recipeBook=null;
                return;
            }
            veil.Show();
            book.Show(veil);
            bool focused=book.TakeFocus(game);
            if(!focused && (quests!=null || panel?.StorageMode==true) && book.CanFocusFrom(game,GetForegroundWindow())){
                // Give Windows one message-loop turn to finish activating the window.
                // Never retry across an Alt-Tab, a closed book or a display change.
                book.PendingGame=game;
                await System.Threading.Tasks.Task.Delay(50);
                if(recipeBook!=book || IsDisposed || book.IsDisposed)return;
                book.PendingGame=0;
                focused=!displayDirty && overlayEnabled && gameWindow==game && book.TakeFocus(game);
            }
            if(!focused){
                WriteLog("BOOK focus unavailable, dismissing");
                book.Close();
                return;
            }
            WriteLog("BOOK open, keyboard focus verified"+shortcut);
        }catch(Exception ex){
            book.Dispose();
            veil.Dispose();
            recipeBook=null;
            WriteLog("BOOK open failed "+ex.Message);
        }
    }

    // Only the explicit book blocks clicks. Never capture a screenshot behind it.
    sealed partial class BookShade:Form {
        public BookShade(){
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.Black;
            Opacity=.65;
            TopMost=true;
            Bounds=Screen.PrimaryScreen.Bounds;
        }
        protected override bool ShowWithoutActivation=>true;
        // Consume clicks in the margins without activating the shade or the game.
        protected override void WndProc(ref Message m){
            if(m.Msg==0x21){m.Result=(IntPtr)4;return;} // MA_NOACTIVATEANDEAT
            base.WndProc(ref m);
        }
    }

    sealed partial class RecipeBook:Form,IMessageFilter {
        readonly CraftAssistant assistant;
        bool Assist=>assistant.Active && scope!=Saved && scope!=Materials;
        Rectangle AssistToggle=>new(510,15,Assist?145:288,44);
        static readonly Rectangle Intro=new(34,79,1360,40);
        int GuideShift=>Assist && assistant.HelpVisible?36:0;
        Rectangle SortBox=>new(588,TopRow-29,210,28);
        void LayoutQuery()=>search.Top=(int)((111+GuideShift)*zoom);
        static readonly Rectangle RefreshBox=new(663,15,95,44),HelpBox=new(765,15,40,44);
        Rectangle Filters=>new(346,149+GuideShift,456,110);
        int Row=>Assist && assistant.Scanned?(assistant.HelpVisible?67:74):80;
        int PageSize=>Assist && assistant.Scanned?5:6;
        int TopRow=>Assist && assistant.Scanned?Filters.Bottom+30:180+GuideShift;
        readonly TextBox search=new();
        public readonly TradePanel marketView;
        readonly QuestHelper questView;
        readonly string[] all,jobs;
        readonly string material;
        readonly float zoom;
        bool dragging;
        string hoverHint;
        Rectangle hotTab;
        int dragOffset;
        int Track=>Row*PageSize;
        int ThumbHeight=>Math.Min(Track,Math.Max(42,Track*PageSize/Math.Max(1,names.Length)));
        int ThumbY=>TopRow+first*(Track-ThumbHeight)/Math.Max(1,names.Length-PageSize);
        string[] names;
        int selected,first;
        string scope;
        bool scoped=>scope!=null && scope==material;
        public bool ReturnFocus {get;private set;}
        public string CloseReasonText {get;private set;}="focus lost";
        Keys closingKey;
        bool filtering;
        public IntPtr PendingGame;
        public bool ShouldDismiss=>!OwnsKeyboard && (PendingGame==0 || !CanFocusFrom(PendingGame,GetForegroundWindow()));
        public static bool FocusAllowed(IntPtr foreground,IntPtr game,IntPtr book,IntPtr veil)=>
            foreground!=0 && (foreground==game || foreground==book || foreground==veil);
        public bool CanFocusFrom(IntPtr game,IntPtr foreground)=>Visible && !IsDisposed && IsHandleCreated &&
            FocusAllowed(foreground,game,Handle,Owner?.Handle??0);
        public bool TakeFocus(IntPtr game){
            var foreground=GetForegroundWindow();
            if(!CanFocusFrom(game,foreground))return false;
            if(foreground!=Handle)SetForegroundWindow(Handle);
            Activate();
            if(questView!=null)questView.Focus();else if(marketView!=null)marketView.FocusSearch();else search.Focus();
            if(!OwnsKeyboard)return false;
            Application.AddMessageFilter(this);
            filtering=true;
            return true;
        }
        public bool OwnsKeyboard=>Visible && IsHandleCreated && GetForegroundWindow()==Handle && ContainsFocus;
        // Only messages belonging to our UI thread and this book. Keep keyboard
        // focus through key-up so a held key cannot repeat into the stash.
        public bool PreFilterMessage(ref Message msg){
            if(msg.Msg!=0x100 && msg.Msg!=0x101)return false;
            var key=(Keys)msg.WParam.ToInt32();
            if(key!=Keys.Escape && key!=(questView!=null?Keys.F4:marketView==null?Keys.F6:marketView.StorageMode?Keys.F8:Keys.F7))return false;
            if(!IsHandleCreated || (msg.HWnd!=Handle && !Contains(Control.FromHandle(msg.HWnd))))return false;
            if(CloseOnRelease(key,msg.Msg==0x100,(msg.LParam.ToInt64() & (1L<<30))!=0) && OwnsKeyboard){
                if(key==Keys.Escape && marketView?.BackToStorage()==true)return true;
                if(menuKey!=null && key==Keys.Escape)DismissMenu();else ExitBook(key.ToString());
            }
            return true;
        }
        bool CloseOnRelease(Keys key,bool down,bool repeat){
            if(down){
                if(!repeat)closingKey=key;
                return false;
            }
            if(closingKey!=key)return false;
            closingKey=Keys.None;
            return true;
        }
        static readonly Rectangle CloseBox=new(1236,15,158,44);
        Rectangle AllBox=>new(34,106+GuideShift,278,50);
        Rectangle JobBox(int i)=>new(34,GuideShift+(material==null?213:263)+i*44,278,44);
        Rectangle ItemBox=>new(34,156+GuideShift,278,50);
        static float BookScale(Size screen)=>.70f*Math.Min(screen.Width/1600f,screen.Height/900f);
        public RecipeBook(Product source,bool saved=false,TradePanel trade=null,Loot owner=null,QuestHelper quests=null){
            assistant=new CraftAssistant(owner,RefreshAssistant);
            Text=Brand+"   /   Crafting Assistant";
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;
            ShowInTaskbar=false;
            DoubleBuffered=true;
            TopMost=true;
            BackColor=Color.FromArgb(22,21,20);
            var screen=Screen.PrimaryScreen.Bounds;
            zoom=BookScale(screen.Size);
            ClientSize=new Size((int)(1430*zoom),(int)(802*zoom));
            Location=new Point((screen.Width-Width)/2,(screen.Height-Height)/2);
            all=Catalog.Recipes.Where(p=>!setup.Hidden.Contains(p.Value.Job))
                .OrderBy(p=>p.Value.Level).ThenBy(p=>p.Key,StringComparer.OrdinalIgnoreCase)
                .Select(p=>p.Key).ToArray();
            jobs=all.Select(n=>Catalog.Recipes[n].Job).Distinct().OrderBy(j=>j,StringComparer.Ordinal).ToArray();
            material=BookRows(source)!=null?source.name:null;
            scope=saved?Saved:material;
            search.BorderStyle=BorderStyle.None;
            search.BackColor=Color.FromArgb(21,21,20);
            search.ForeColor=Paper;
            search.Font=UiFont.Pixels(18*zoom);
            search.PlaceholderText="Recipe or ingredient";
            search.SetBounds((int)(391*zoom),(int)(111*zoom),(int)(390*zoom),(int)(32*zoom));
            search.TextChanged+=delegate{Filter();};
            Controls.Add(search);
            marketView=trade;
            questView=quests;
            if(quests!=null){
                names=[];
                Text=Brand+"   /   "+"Quests";
                Bounds=quests.WindowBounds;
                search.Visible=false;
                quests.Dock=DockStyle.Fill;
                quests.Dismiss=()=>ExitBook("close");
                Controls.Add(quests);
                quests.BringToFront();
                return;
            }
            if(trade==null && owner!=null)assistant.Toggle();
            if(trade!=null){
                Text=Brand+(trade.StorageMode?"   /   My Stash":"   /   Trading Post");
                trade.Dock=DockStyle.Fill;
                trade.Dismiss=()=>ExitBook("close");
                search.Visible=false;
                Controls.Add(trade);
                trade.BringToFront();
            }
            Filter();
        }
        bool Matches(string name,string category)=>category==null || (category==Saved?wishes.ContainsKey(name):category==material?
            Catalog.Recipes[name].Parts.ContainsKey(category):Catalog.Recipes[name].Job==category);
        void Navigate(string category){
            scope=category;
            if(search.TextLength>0)search.Clear();else Filter();
        }
        public void SyncAssistant()=>assistant.Sync();
        void RefreshAssistant(){
            if(!Assist)return;
            string keep=names.ElementAtOrDefault(selected);
            var prior=info;
            int page=usesPage;
            Filter();
            int index=Array.IndexOf(names,keep);
            if(index>=0){SelectRow(index);info=prior;usesPage=page;}
        }
        readonly Dictionary<string,int> filteredCounts=new();
        void Filter(){
            LayoutQuery();
            string q=search.Text.Trim();
            bool Match(string s)=>s.Contains(q,StringComparison.OrdinalIgnoreCase);
            names=scope==Materials?needed.Keys.Where(Match).OrderBy(n=>n).ToArray():all.Where(name=>Matches(name,scope) &&
                (Match(name) || Catalog.Recipes[name].Parts.Keys.Any(Match))).ToArray();
            filteredCounts.Clear();
            if(Assist && assistant.Scanned){
                var allowed=assistant.Apply(all);
                foreach(var n in allowed){
                    var job=Catalog.Recipes[n].Job;
                    filteredCounts[job]=filteredCounts.GetValueOrDefault(job)+1;
                }
                if(material!=null)filteredCounts[material]=allowed.Count(n=>Matches(n,material));
                names=allowed.Intersect(names).ToArray();
            }
            if(scope==Saved)names=names.Concat(wishes.Keys.Where(k=>Plain(k)!=k && Match(Plain(k))).OrderBy(Plain)).ToArray();
            info=menuKey=hotLink=null;
            usesPage=0;
            first=selected=0;
            Invalidate();
        }
        void ScrollRows(int row){
            first=Math.Clamp(row,0,Math.Max(0,names.Length-PageSize));
            Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            if(questView!=null)return;
            if(menuKey!=null)return;
            int y=(int)(e.Y/zoom);
            int x=(int)(e.X/zoom);
            if(e.Button==MouseButtons.Left && (!Assist || assistant.Scanned) && names.Length>0 && Detail==null && !Overview && batch.Track.Contains(x,y)){
                dragRecipe=names[selected];
                Capture=true;
                SetCrafts(dragRecipe,batch.At(x));
                return;
            }
            if(e.Button!=MouseButtons.Left || names.Length<=PageSize || e.X/zoom<778 || e.X/zoom>804 ||
                y<TopRow || y>=TopRow+Track)return;
            if(y<ThumbY || y>=ThumbY+ThumbHeight){ScrollRows(first+(y<ThumbY?-PageSize:PageSize));return;}
            dragOffset=y-ThumbY;
            dragging=Capture=true;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(questView!=null)return;
            var p=new Point((int)(e.X/zoom),(int)(e.Y/zoom));
            if(menuKey!=null){Cursor=popup.Contains(p)?Cursors.Hand:Cursors.Default;return;}
            if(dragRecipe!=null){
                SetCrafts(dragRecipe,batch.At(p.X));
                return;
            }
            var link=LinkAt(p);
            string hint=MaterialTab.Contains(p)?"Combined wishlist ingredients. Owned items are not deducted.":null;
            if(Assist){
                if(HelpBox.Contains(p))hint="Choose a profession, pick an item, then set the quantity.";
                else if(RefreshBox.Contains(p))hint=assistant.InStorage?"Close this panel and scan General Storage again.":"Start a fresh scan when General Storage is visible.";
                else hint=assistant.Tip(Filters,p)??hint;
            }
            int index=first+(p.Y-TopRow)/Row;
            if(p.X>=731 && p.X<778 && p.Y>=TopRow && p.Y<TopRow+PageSize*Row && index<names.Length){
                string key=names[index];
                hint=wishes.ContainsKey(IsMaterial(key)?Pin+Plain(key):key)?"Remove from wishlist":"Add to wishlist";
            }
            var tab=WishTab.Contains(p)?WishTab:MaterialTab.Contains(p)?MaterialTab:Rectangle.Empty;
            if(hotLink!=link || hoverHint!=hint || hotTab!=tab){
                hotTab=tab;hotLink=link;hoverHint=hint;Invalidate();
            }
            Cursor=AssistToggle.Contains(p) || Assist && (Filters.Contains(p) || SortBox.Contains(p) || assistant.HelpVisible && CraftAssistant.Dismiss(Intro).Contains(p) || HelpBox.Contains(p) || RefreshBox.Contains(p)) || link!=null || (p.X>=731 && p.X<778 && p.Y>=TopRow && p.Y<TopRow+Math.Min(PageSize,names.Length-first)*Row) || (names.Length>0 && (!Overview && TrackBox.Contains(p) || Assist && Detail==null && PlanBox.Contains(p))) ||
                (Detail!=null && (PrevBox.Contains(p) || NextBox.Contains(p) || (TitleBox.Contains(p) && all.Contains(Detail)))) ||
                (names.Length>0 && Detail==null && !Overview && (
                batch.Max.Contains(p) || batch.Plus.Contains(p) || batch.Minus.Contains(p) || batch.Track.Contains(p))) ||
                WishTab.Contains(p) || MaterialTab.Contains(p) || (trail.Count>0 && BackBox.Contains(p))
                ? Cursors.Hand:Cursors.Default;
            if(dragging && names.Length>PageSize)
                ScrollRows((int)Math.Round((e.Y/zoom-TopRow-dragOffset)*(names.Length-PageSize)/(Track-ThumbHeight)));
        }
        protected override void OnMouseLeave(EventArgs e){
            if(hoverHint!=null || hotLink!=null || !hotTab.IsEmpty){hotTab=Rectangle.Empty;hoverHint=hotLink=null;Invalidate();}
            base.OnMouseLeave(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture){dragging=false;dragRecipe=null;}
            base.OnMouseCaptureChanged(e);
        }
        void SelectRow(int index){
            if(names.Length==0)return;
            info=hotLink=null;
            usesPage=0;
            selected=Math.Clamp(index,0,names.Length-1);
            ScrollRows(Math.Clamp(first,Math.Max(0,selected-PageSize+1),selected));
            Invalidate();
        }
        void ExitBook(string reason="button"){
            ReturnFocus=OwnsKeyboard;
            CloseReasonText=reason;
            Close();
        }
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            if(Visible && !Disposing && !ReturnFocus)BeginInvoke(new Action(()=>{if(!IsDisposed && Visible && ShouldDismiss)Close();}));
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(questView!=null || marketView!=null)return base.ProcessCmdKey(ref msg,key);
            if(menuKey!=null){DismissMenu();return true;}
            switch(key){
                case Keys.Down:SelectRow(selected+1);return true;
                case Keys.Up:SelectRow(selected-1);return true;
                case Keys.PageDown:SelectRow(selected+PageSize);return true;
                case Keys.PageUp:SelectRow(selected-PageSize);return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            if(questView!=null)return;
            if(menuKey!=null)DismissMenu();
            ScrollRows(first-Math.Sign(e.Delta));
        }
        void ClickAt(Point p){
            if(menuKey!=null){
                var key=menuKey;
                DismissMenu();
                if(popup.Contains(p) && p.Y>=popup.Top+44)ToggleWish(key,false);
                return;
            }
            if(Assist && HelpBox.Contains(p)){assistant.Help(assistant.HelpVisible);LayoutQuery();Invalidate();return;}
            if(Assist && assistant.HelpVisible && CraftAssistant.Dismiss(Intro).Contains(p)){assistant.Help(true);LayoutQuery();Invalidate();return;}
            if(Assist && assistant.Scanned && SortBox.Contains(p)){assistant.SortNext();Filter();return;}
            if(Assist && RefreshBox.Contains(p)){
                if(assistant.CanRefresh){
                    assistant.RequestScan();
                    if(OwnsKeyboard && assistant.InStorage)ExitBook("rescan");
                }
                return;
            }
            if(AssistToggle.Contains(p)){
                if(scope==Saved || scope==Materials){
                    scope=null;
                    if(!assistant.Active)assistant.Toggle();
                }else assistant.Toggle();
                Filter();
                return;
            }
            if(Assist && assistant.Scanned)for(int i=0;i<4;i++){
                if(!CraftAssistant.Chip(Filters,i).Contains(p))continue;
                assistant.Choose(i);Filter();return;
            }
            if(PlannerClick(p))return;
            if(CloseBox.Contains(p)){ExitBook();return;}
            if(AllBox.Contains(p)){if(Assist){assistant.Filter=CraftFilter.All;assistant.ResetSort();}Navigate(null);return;}
            if(material!=null && ItemBox.Contains(p)){Navigate(material);return;}
            for(int i=0;i<jobs.Length;i++)
                if(JobBox(i).Contains(p)){Navigate(jobs[i]);return;}
            if(p.X>=346 && p.X<778 && p.Y>=TopRow && p.Y<TopRow+PageSize*Row){
                int index=first+(p.Y-TopRow)/Row;
                if(index<names.Length){
                    if(p.X>=731){
                        var key=names[index];
                        ToggleWish(IsMaterial(key)?Pin+Plain(key):key,false);
                    }else SelectRow(index);
                }
            }
        }
        protected override void OnMouseClick(MouseEventArgs e){
            if(questView!=null)return;
            var p=new Point((int)(e.X/zoom),(int)(e.Y/zoom));
            if(dragRecipe!=null)return;
            if(e.Button==MouseButtons.Right)ShowMenu(p);
            else if(e.Button==MouseButtons.Left)ClickAt(p);
        }
        protected override void OnPaint(PaintEventArgs e){
            if(questView!=null || marketView!=null)return;
            var state=e.Graphics.Save();
            e.Graphics.ScaleTransform(zoom,zoom);
            PaintPage(e.Graphics);
            PaintMenu(e.Graphics);
            e.Graphics.Restore(state);
            OverlayFrame(e.Graphics,ClientRectangle,Math.Max(40,(int)(84*zoom)));
        }
        void PaintPage(Graphics g){
            g.Clear(AtlasInk);
            using var gold=new SolidBrush(AtlasGold);
            using var muted=new SolidBrush(AtlasSoft);
            using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,
                FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
            void Label(string text,Rectangle rect,int size,Brush ink,bool center=false,bool bold=false){
                using var font=UiFont.Pixels(size,bold?UiFont.Weight.Bold:UiFont.Weight.Regular);
                fmt.Alignment=center?StringAlignment.Center:StringAlignment.Near;
                FaceText(g,text,font,ink,rect,fmt);
            }
            using var rule=new Pen(AtlasRule);
            Label(Assist?"Crafting Assistant":"Recipe book",new(34,Assist?6:15,302,Assist?40:68),Assist?27:32,Brushes.WhiteSmoke,bold:true);
            if(Assist){
                Label("See what you can make from your stash.",new(34,45,310,25),14,muted);
                if(trail.Count==0 && assistant.Scanned)Label(assistant.Updated,new(343,18,162,48),13,muted,true);
            }
            void Category(string category,Rectangle box){
                bool chosen=category==scope && !(category==null && Assist && assistant.Scanned && assistant.Filter!=CraftFilter.All);
                RecipeRow(g,box,chosen);
                if(!chosen && scope==Saved && names.Length>0 && Detail==null && category==Catalog.Recipes[names[selected]].Job)
                    g.FillRectangle(gold,box.X,box.Y+6,3,box.Height-12);
                int x=box.X+12;
                var group=all.Where(n=>Matches(n,category)).ToArray();
                if(category!=null && group.Length>0){
                    PriceLayer.Tile(g,new Rectangle(x,box.Y+(box.Height-32)/2,32,32),category==material?material:group[0]);
                    x+=44;
                }
                int count=category!=null && Assist && assistant.Scanned?filteredCounts.GetValueOrDefault(category):group.Length;
                var ink=chosen?gold:count==0?Brushes.Gray:Brushes.WhiteSmoke;
                Label(category??"View all recipes",new Rectangle(x,box.Y,box.Right-x-46,box.Height),17,ink,bold:true);
                Label(count.ToString(),new Rectangle(box.Right-46,box.Y,46,box.Height),16,count==0?Brushes.Gray:muted,true);
            }
            void Tab(Rectangle r,string caption,int count,bool active){
                DashBox(g,r,active?Color.FromArgb(56,46,31):hotTab==r?Color.FromArgb(47,46,42):AtlasRail,active?AtlasGold:hotTab==r?AtlasSoft:AtlasRule);
                int split=r.X+129;
                g.DrawLine(rule,split,r.Top+10,split,r.Bottom-10);
                Label(caption,new(r.X+1,r.Y,127,r.Height),18,active?gold:Brushes.WhiteSmoke,true,true);
                Label(count.ToString(),new(split,r.Y,r.Right-split,r.Height),17,gold,true);
            }
            void ActionBox(Rectangle r,string caption,bool accent){
                bool primary=accent && r.Y==TrackBox.Y;
                DashBox(g,r,primary?AtlasGold:AtlasRail,primary?Color.Wheat:AtlasRule,3);
                Label(caption,r,r==batch.Max?14:18,primary?Brushes.Black:Brushes.WhiteSmoke,true,true);
            }
            if(trail.Count>0)ActionBox(BackBox,"‹   Back",false);
            if(scope==Saved || scope==Materials)ActionBox(AssistToggle,"Crafting Assistant",false);
            else assistant.Controls(g,AssistToggle,Filters,16);
            if(Assist){
                ActionBox(HelpBox,"?",false);
                if(assistant.CanRefresh)ActionBox(RefreshBox,"Rescan",false);
                else Label(setup.MyStash?"Pending":"Scan off",RefreshBox,15,muted,true);
                assistant.Explain(g,Intro,15);
            }
            Tab(WishTab,"☆ Wishlist",all.Count(wishes.ContainsKey)+wishes.Keys.Count(k=>Plain(k)!=k),scope==Saved);
            Tab(MaterialTab,"Materials",needed.Count,scope==Materials);
            ActionBox(CloseBox,"Esc    Close",false);
            g.DrawLine(rule,0,Assist?74:90,1430,Assist?74:90);
            g.DrawLine(rule,324,90+GuideShift,324,718);
            g.DrawLine(rule,817,90+GuideShift,817,718);
            Category(null,AllBox);
            if(material!=null)Category(material,ItemBox);
            Label(Assist?"PROFESSIONS   ·   MATCHES":"PROFESSIONS",new Rectangle(46,JobBox(0).Y-44,250,42),15,gold);
            for(int i=0;i<jobs.Length;i++)Category(jobs[i],JobBox(i));
            using var bg=new SolidBrush(search.BackColor);
            g.FillRectangle(bg,346,102+GuideShift,452,42);
            g.DrawRectangle(rule,346,102+GuideShift,452,42);
            using(var glass=new Pen(AtlasSoft,1.8f)){
                g.DrawEllipse(glass,361,114+GuideShift,14,14);
                g.DrawLine(glass,373,126+GuideShift,380,133+GuideShift);
            }
            if(Assist && assistant.Scanned){
                Label(assistant.Results(names.Length),new Rectangle(346,TopRow-29,240,28),15,muted);
                Label("Sort by "+assistant.SortLabel+"  ↕",SortBox,15,gold,true);
            }else if(!Assist){
                Label(scoped?"Uses "+material:scope??"All professions",new Rectangle(346,TopRow-27,300,26),15,gold);
                Label(names.Length+(names.Length==1?" result":" results"),new Rectangle(648,TopRow-27,150,26),15,muted,true);
            }
            if(hoverHint!=null)Label(hoverHint,new Rectangle(36,721,565,38),16,muted);
            if(wishReadError || savingFailed)Label("Could not save wishlist. Check local files.",new(840,721,550,38),16,Brushes.LightCoral,true);
            if(Assist && (!assistant.Scanned || names.Length==0)){
                assistant.Draw(g,null,1,new(846,112+GuideShift,547,74),0,0,560,PriceLayer.Tile,null);
                if(names.Length==0)return;
            }
            if(names.Length==0){
                Label((scope==Saved || scope==Materials) && search.TextLength==0?"Right-click a recipe or material to add it.":"No matches in this section.",new Rectangle(346,200,425,60),18,muted);
                return;
            }
            for(int i=first;i<Math.Min(names.Length,first+PageSize);i++){
                int y=TopRow+(i-first)*Row;
                string title=Plain(names[i]);
                var r=IsMaterial(names[i])?null:Catalog.Recipes[title];
                RecipeRow(g,new(346,y,428,Row),i==selected);
                PriceLayer.Tile(g,new Rectangle(358,y+(Row-56)/2,56,56),title);
                bool ready=Assist && assistant.Ready;
                if(ready)assistant.DrawLimit(g,title,new(643,y+6,84,Row-12),i==selected);
                Label(title,new Rectangle(432,y+6,ready?209:296,36),18,i==selected?gold:Brushes.WhiteSmoke,bold:true);
                if(Assist && assistant.Scanned && !ready)Label(assistant.RowHint(title),new Rectangle(432,y+Row/2,300,Row/2-3),15,muted);
                else Label(r==null?(scope==Saved?"Material":"Target × "+needed[title]):r.Job+" · Lv. "+r.Level,new Rectangle(432,y+Row/2,ready?209:300,Row/2-3),15,muted);
                WishStar(g,751,y+Row/2,10,wishes.ContainsKey(r==null?Pin+title:title));
            }
            if(names.Length>PageSize){
                g.FillRectangle(Brushes.DimGray,789,TopRow,2,Track);
                g.FillRectangle(gold,787,ThumbY,6,ThumbHeight);
            }
            if(Assist && !assistant.Scanned)return;
            var name=Detail??names[selected];
            int ty=100+GuideShift;
            int icon=GuideShift>0?52:75;
            PriceLayer.Tile(g,new Rectangle(846,ty,icon,icon),name);
            Label(Detail!=null?(all.Contains(name)?"MATERIAL   ·   OPEN RECIPE  ›":"MATERIAL"):Catalog.Recipes[name].Job.ToUpperInvariant()+"    ·    LV. "+Catalog.Recipes[name].Level,
                new Rectangle(846+icon+14,ty,453,24),15,gold);
            Label(name,new Rectangle(846+icon+14,ty+24,Detail==null?365-icon:453,32),Detail==null && name.Length>20?18:23,Brushes.WhiteSmoke,bold:true);
            if(Assist && Detail==null)ActionBox(PlanBox,assistant.PlanLabel,false);
            else if(Detail==null){
                Label("Sell value each",new Rectangle(1230,ty,163,24),15,muted,true);
                AmountAt(ValueOf(name),1390,ty+40,160);
            }
            void AmountAt(long? amount,int right,int y,int width){
                if(amount.HasValue)CardMoney(g,Math.Abs(amount.Value),right,y,19,width,StringAlignment.Far,compact:true);
                else Label("Unknown",new Rectangle(right-96,y-17,96,34),16,muted,true);
            }
            if(Detail!=null){
                int qty=needed.GetValueOrDefault(name);
                Label("Sell value each",new Rectangle(846,190,300,32),17,muted);
                AmountAt(ValueOf(name),1385,206,210);
                if(qty>0){
                    Label("Wishlist target   × "+qty,new Rectangle(846,222,320,32),18,gold);
                    AmountAt(ValueOf(name)*qty,1385,238,210);
                }
                var uses=Uses(name);
                Label("USED IN   ·   "+uses.Length+(uses.Length==1?" RECIPE":" RECIPES"),new Rectangle(846,254,390,40),16,gold);
                if(usesPage>0)ActionBox(PrevBox,"‹",false);
                if((usesPage+1)*PerPage<uses.Length)ActionBox(NextBox,"›",false);
                int y=304;
                foreach(var n in uses.Skip(usesPage*PerPage).Take(PerPage)){
                    RecipeRow(g,new(846,y,547,53),false,n==hotLink);
                    PriceLayer.Tile(g,new Rectangle(850,y+5,42,42),n);
                    Label(n,new Rectangle(906,y,330,53),17,Brushes.WhiteSmoke,bold:true);
                    if(wishes.ContainsKey(n))WishStar(g,1244,y+26,8);
                    int units=Catalog.Recipes[n].Parts[name];
                    string usage=wishes.TryGetValue(n,out var tracked)?$"× {units*tracked.Crafts} total":$"× {units} / craft";
                    Label(usage,new Rectangle(1260,y,130,53),16,muted,true);
                    y+=53;
                }
                ActionBox(TrackBox,wishes.ContainsKey(Pin+name)?"Remove material from wishlist":"Add material to wishlist",true);
                return;
            }
            var plan=Current(name);
            if(Assist)assistant.Draw(g,name,plan.Crafts,new(846,GainTop,547,GainHeight),TableGap,PartH,550,
                PriceLayer.Tile,(item,_)=>hotLink==item);
            else PaintEstimate(g,name,plan,new(846,GainTop,547,GainHeight),TableGap,PartH,
                all.Contains,(item,_)=>hotLink==item,PriceLayer.Tile);
            if(Overview){
                Label(assistant.Status,new Rectangle(846,640,547,32),14,muted);
                return;
            }
            int by=batch.Bounds.Y;
            g.DrawLine(rule,846,by-9,1393,by-9);
            Label("Quantity",new Rectangle(846,by,65,batch.Bounds.Height),14,muted);
            ActionBox(batch.Minus,"−",false);
            batch.Draw(g,plan.Crafts);
            Label(plan.Crafts.ToString(),new Rectangle(batch.Track.Right,by,54,batch.Bounds.Height),20,gold,true);
            ActionBox(batch.Plus,"+",false);
            ActionBox(batch.Max,batch.Label,false);
            Label(Assist?assistant.Status:"Vendor estimate   ·   1 item per craft",
                new Rectangle(846,602,547,32),15,Assist && assistant.Estimated?gold:muted);
            Label("Wishlist saves your plan. Your stash stays unchanged.",new Rectangle(846,688,547,28),14,muted,true);
            var saved=wishes.GetValueOrDefault(name);
            if(saved!=null && saved!=plan){
                ActionBox(TrackBox with{Width=280},CraftAction(saved,plan),true);
                ActionBox(RemoveBox,"Remove from wishlist",false);
            }else ActionBox(TrackBox,CraftAction(saved,plan),true);
        }

        protected override void Dispose(bool disposing){
            if(disposing)assistant?.Dispose();
            if(disposing && filtering){Application.RemoveMessageFilter(this);filtering=false;}
            if(disposing && !IsDisposed)search.Font.Dispose();
            base.Dispose(disposing);
        }
    }
}
