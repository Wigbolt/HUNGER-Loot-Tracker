// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

partial class Loot {
    // Change this key only for a new feature tour, not for each patch.
    const string Tour="setup-v3";
    static SetupOptions setup=new();
    static Dictionary<string,string[]> visibleRecipes;
    static string SetupPath=>Path.Combine(Path.GetDirectoryName(positionFile),"quick-setup.json");
    static Dictionary<string,string[]> FilterRecipes(SetupOptions options){
        var result=new Dictionary<string,string[]>();
        if(!options.Recipes && !options.BookEnabled)return result;
        foreach(var pair in craftHints){
            var rows=pair.Value.Where(row=>{
                int split=row.LastIndexOf(" ×",StringComparison.Ordinal);
                return split>0 && Catalog.Recipes.TryGetValue(row.Substring(0,split),out var recipe)
                    && !options.Hidden.Contains(recipe.Job);
            }).ToArray();
            if(rows.Length>0)result.Add(pair.Key,rows);
        }
        return result;
    }
    static bool LoadSetup(Func<bool> retry=null){
        for(int attempt=0;;attempt++){
            try{
                setup=attempt==0?SetupStore.Load(SetupPath):SetupStore.ReadExisting(SetupPath);
                break;
            }catch(JsonException e){
                // Preserve the existing setup wizard for damaged preferences.
                WarnOnce("Setup preferences",e);
                setup=new(){Market=false};
                break;
            }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
                // Never offer to save defaults over a file we couldn't read.
                WarnOnce("Setup preferences",e);
                setup=new(){Market=false};
                if(attempt<2){System.Threading.Thread.Sleep(100);continue;}
                if(retry?.Invoke()!=true)return false;
            }
        }
        visibleRecipes=FilterRecipes(setup);
        return true;
    }
    enum WelcomeKind { None,First,Returning }
    static WelcomeKind WelcomeFor(string seen,bool guide,int runs,bool configured)=>
        seen==Tour?WelcomeKind.None:guide || runs>0 || configured?WelcomeKind.Returning:WelcomeKind.First;

    bool StartupWelcome(){
        if(IsDisposed || Disposing)return false;
        var kind=WelcomeFor(setup.Seen,File.Exists(GuideFile),journal.Count,
            File.Exists(StylePath) || File.Exists(positionFile) || File.Exists(SetupPath));
        if(kind!=WelcomeKind.None){
            if(!ShowWelcome(this,kind==WelcomeKind.Returning))return false;
        }else if(!setup.InventoryPricesIntroduced){
            using var intro=InventoryIntro(SetupPath);
            intro.ShowDialog(this);
        }
        if(!setup.QuestsIntroduced){
            using var intro=QuestIntroduction(SetupPath);
            intro.ShowDialog(this);
        }
        if(!Pilot.Configured){
            using var trading=TraderIntroduction(Pilot);
            trading.ShowDialog(this);
        }
        return true;
    }
    bool ShowWelcome(Form parent,bool returning){
        using var dialog=WelcomeWindow(returning);
        return dialog.ShowDialog(parent)==DialogResult.OK;
    }

    partial class PriceLayer {
        public static Bitmap Example(bool show){
            using var stream=Resource("guide");
            using var shot=new Bitmap(stream);
            var image=new Bitmap(540,720);
            using var g=Graphics.FromImage(image);
            g.Clear(Color.FromArgb(21,19,17));
            g.DrawImageUnscaled(shot,0,0);
            if(!show || !craftHints.TryGetValue("Flour",out var rows))return image;
            int index=Array.FindIndex(rows,r=>Output(r)=="Fresh Baguette");
            if(index<0)return image;
            using var strip=MakeStrip(rows,484,index);
            using var detail=MakeDetail(Output(rows[index]),484);
            g.DrawImageUnscaled(strip,28,365);
            int x=28+Center(484,rows.Length,index);
            using var thread=new Pen(Gold,2);
            g.DrawLine(thread,x,477,x,518);
            g.DrawImageUnscaled(detail,28,518);
            return image;
        }
    }

    sealed class PriceChoice:RadioButton {
        public PriceChoice(){DoubleBuffered=true;Cursor=Cursors.Hand;AutoSize=false;}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            DashBox(g,ClientRectangle,Checked?BookAccent:AtlasRail,hot?AtlasPaper:Checked?BookAccent:AtlasRule,4);
            DashText(g,Text,ClientRectangle,14,Checked?AtlasInk:AtlasPaper,true,true);
            if(Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-4,-4));
        }
    }

    static readonly string[] SetupPages={"Overlay","Crafting","Professions","Trading Post","Raids","Quests"};
    sealed class SetupLink:Button {
        public bool Active;
        public string Detail;
        public SetupLink(){DoubleBuffered=true;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            if(Detail==null){
                BookNavigation(g,ClientRectangle,hot,Active);
                DashText(g,Text,ClientRectangle,15,Active?BookAccent:AtlasPaper,true,true);
            }else{
                if(hot)BookHighlight(g,ClientRectangle);
                DashText(g,Text,new(14,0,156,Height),16,hot?BookAccent:AtlasPaper,true);
                DashText(g,Detail,new(179,0,Width-220,Height),14,AtlasSoft);
                DashText(g,"›",new(Width-34,0,30,Height),22,BookAccent);
                using var rule=new Pen(AtlasRule);
                g.DrawLine(rule,0,Height-1,Width,Height-1);
            }
        }
    }

    void ApplyPreferences(SetupOptions options,int mode,bool editing){
        bool marketChanged=setup.Market!=options.Market;
        setup=options;
        ApplyQuestPreferences();
        HideBagPrices();
        visibleRecipes=FilterRecipes(options);
        RefreshNeeded();
        showPrices.Checked=options.ContainerPrices;
        showGain.Checked=options.Gains;
        hoverEnabled.Checked=options.Hover;
        ReleaseRecipeKey();
        CloseBuddyTools();
        stashItem=lastHubItem=null;
        hover.Clear();
        prices.ClearAll();
        if(autoStart!=options.AutoStart){
            autoStart=options.AutoStart.Value;
            ClearSearch();
            cycle=new RaidCycle();
            if(start==null){
                readyForBag=false;
                hud.message=AwaitingSpawn?cycle.Status:"Open Tab or a loot panel";
                hud.Invalidate();
            }
            UpdateOverview();
            Invalidate();
        }
        if(autoReport!=options.AutoEnd){
            autoReport=options.AutoEnd.Value;
            resultSequence.Clear();
        }
        matchAlerts=options.MatchAlerts.Value;
        if(!matchAlerts || !autoStart){
            watch?.Cancel();
            toast?.Close();
        }
        if(overlayEnabled!=(mode>=0))Toggle();
        if(marketChanged){
            if(!setup.Market){StopMarketSync();marketSnapshot=null;}
            else if(editing)StartMarketSync();
            RefreshTrading();
        }
        if(atlasBook?.Visible==true)atlasBook.Sync();
    }

    static void SaveWelcome(string path,SetupOptions options,string stylePath,HudStyle current,int mode,
        Action<HudStyle> applyStyle,Action saveProfile,Action applyPreferences=null){
        HudStyle next=null;
        if(mode>=0 && current.mode!=mode){
            next=HudStyle.Parse(current.Encode());
            next.mode=mode;
        }
        SetupStore.Save(path,options,stylePath,next?.Encode(),saveProfile,()=>{
            if(next!=null)applyStyle(next);
            applyPreferences?.Invoke();
        });
    }

    Form WelcomeWindow(bool returning,string preferencesPath=null,int initialPage=-1){
        bool editing=initialPage>=0;
        int step=Math.Max(0,initialPage),mode=overlayEnabled?hud.style.mode:-1;
        var area=Screen.FromControl(this).WorkingArea;
        var form=ReportWindow(Brand+(editing?"  /  Preferences":"  /  Quick setup"),
            Math.Min(940,area.Width-32),Math.Min(610,area.Height-54));
        form.Name="TrackerSettings";
        form.AutoScroll=true;
        form.AutoScrollMinSize=new Size(910,610);
        var tabs=new List<SetupLink>();
        var pages=new List<(Control control,int page)>();
        for(int i=0;i<SetupPages.Length;i++){
            var tab=new SetupLink{Text=(i+1)+"   "+SetupPages[i],Bounds=new(32+147*i,76,141,42)};
            tabs.Add(tab);
            form.Controls.Add(tab);

        }
        PanelCheck Option(int page,int row,string text,string note,bool value){
            var b=new PanelCheck{Text=text,AccessibleDescription=note,Checked=value,
                Bounds=page==0?new(32,267+(row-1)*64,476,64):new(32,211+row*75,476,73)};
            b.CheckedChanged+=delegate{form.Invalidate();};
            form.Controls.Add(b);
            pages.Add((b,page));
            return b;
        }
        string[] modes=[..HudStyle.Modes,"Off"];
        string ModeLabel()=> "Overlay visibility     ·     "+modes[mode<0?modes.Length-1:mode]+"    ▾";
        var visibility=ReportButton(form,ModeLabel(),32,225,476);
        pages.Add((visibility,0));
        // WinForms still uses the dropdown after Closed while processing a mouse click.
        var menu=visibility.ContextMenuStrip=QuickMenu();
        form.Disposed+=delegate{menu.Dispose();};
        for(int i=0;i<modes.Length;i++){
            int m=i==modes.Length-1?-1:i;
            menu.Items.Add(modes[i],null,delegate{
                mode=m;visibility.Text=ModeLabel();form.Invalidate();
            });
        }
        menu.Opening+=delegate{
            for(int i=0;i<modes.Length;i++)
                menu.Items[i].Text=(i==(mode<0?modes.Length-1:mode)?"✓   ":"     ")+modes[i];
        };
        visibility.Click+=delegate{menu.Show(visibility,0,visibility.Height);};
        var containers=Option(0,1,"Container prices","Show values on items while looting.",showPrices.Checked);
        var hovering=Option(0,2,"Hover prices","Show the vendor value as you point at an item.",hoverEnabled.Checked);
        var bag=Option(0,0,"Inventory prices","Raid prices can appear in recordings.",setup.InventoryPrices);
        bag.Bounds=new Rectangle(550,380,344,64);
        string[] sizes={"Small","Medium","Large"};
        int sizeIndex=Math.Clamp(setup.InventoryPriceSize,0,2);
        int styleIndex=Math.Clamp(setup.InventoryPriceStyle,0,InventoryLayer.Styles.Length-1);
        string StyleLabel()=>((char)('A'+styleIndex))+"  "+InventoryLayer.Styles[styleIndex]+"   ▸";
        var styleButton=ReportButton(form,StyleLabel(),550,454,140);
        styleButton.AccessibleName="Inventory price style";
        pages.Add((styleButton,0));
        styleButton.Click+=delegate{
            styleIndex=(styleIndex+1)%InventoryLayer.Styles.Length;
            styleButton.Text=StyleLabel();
            form.Invalidate();
        };
        string SizeLabel()=>sizes[sizeIndex]+"   ▸";
        var sizeButton=ReportButton(form,SizeLabel(),698,454,105);
        sizeButton.AccessibleName="Inventory label size";
        pages.Add((sizeButton,0));
        styleButton.Enabled=sizeButton.Enabled=bag.Checked;
        bag.CheckedChanged+=delegate{styleButton.Enabled=sizeButton.Enabled=bag.Checked;};
        sizeButton.Click+=delegate{sizeIndex=(sizeIndex+1)%sizes.Length;sizeButton.Text=SizeLabel();form.Invalidate();};
        PriceChoice PriceMode(string text,int x,int width,bool selected){
            var choice=new PriceChoice{Text=text,Bounds=new(x,408,width,38),Checked=selected,
                AccessibleDescription="Price display for hover and container labels"};
            choice.CheckedChanged+=delegate{form.Invalidate();};
            form.Controls.Add(choice);
            pages.Add((choice,0));
            return choice;
        }
        PriceMode("Per stack (default)",246,152,!setup.IndividualPrices);
        var individual=PriceMode("Per item",404,96,setup.IndividualPrices);
        var gains=Option(0,4,"Loot gains","Show a brief amount when you pick up loot.",showGain.Checked);
        var book=Option(1,0,"Crafting Assistant   ·   F6","Open crafting tools anywhere in the Château.",setup.BookEnabled);
        var hints=Option(1,1,"Recipe hints","See recipes on hover. Hold Alt in a raid.",setup.Recipes);
        var stars=Option(1,2,"Wishlist markers","Mark ingredients you need on the loot overlay.",setup.WishlistMarks);
        var shortcuts=Option(1,3,"Stash shortcut bar","Show available stash shortcuts and value.",setup.Shortcuts);
        var jobs=Catalog.Recipes.Values.Select(r=>r.Job).Distinct().OrderBy(j=>j).ToArray();
        var professions=new List<PanelCheck>();
        for(int i=0;i<jobs.Length;i++){
            var b=Option(2,0,jobs[i],"",!setup.Hidden.Contains(jobs[i]));
            b.Bounds=new(32+314*(i%3),230+86*(i/3),248,68);
            professions.Add(b);
        }
        var all=ReportButton(form,"Select all",754,147,154);
        all.Click+=delegate{foreach(var job in professions)job.Checked=true;};
        pages.Add((all,2));
        var marketData=Option(3,0,"Market data","Refresh HUNGER Companion prices every 5 minutes.",setup.Market);
        var trade=Option(3,1,"Trading Post   ·   F7","Open all orders or hover an item to see its offers.",setup.TradeKey);
        var bids=Option(3,2,"Bid hints","Show higher bids beneath the item tooltip.",setup.BidHints);
        var storage=Option(3,3,"My Stash   ·   F8","Scan items and weapons and save totals locally.",setup.MyStash);
        string selectedProfile=editing && preferencesPath==null?ActiveTraderProfile:"Main";
        if(editing){
            string ProfileLabel()=>"Trader profile   ·   "+selectedProfile+"    ▾";
            var profile=ReportButton(form,ProfileLabel(),548,399,348);
            pages.Add((profile,3));
            var profiles=profile.ContextMenuStrip=QuickMenu();
            form.Disposed+=delegate{profiles.Dispose();};
            foreach(string choice in new[]{"Main","Second"})
                profiles.Items.Add(choice,null,delegate{selectedProfile=choice;profile.Text=ProfileLabel();});
            profile.Click+=delegate{profiles.Show(profile,0,profile.Height);};
            var community=ReportButton(form,"Community prices",608,454,228);
            pages.Add((community,3));
            community.Click+=delegate{
                PilotOptions(form,Pilot);
                if(Pilot.Mode!=0){
                    _=Pilot.Refresh();
                    _=LoadPilotRanks();
                }
            };
        }
        var startRaid=Option(4,0,"Auto raid start","Detect your spawn and track the expedition.",autoStart);
        var endRaid=Option(4,1,"Auto raid end","Recognize the results screen and finish the run.",autoReport);
        var alerts=Option(4,2,"Match alerts","Notify me after Alt+Tab while queued.",matchAlerts);
        var sound=Option(4,3,"Alert sound","Play a sound when a match is found.",setup.Sound);
        var play=ReportButton(form,"Play sample",637,434,170);
        play.Click+=delegate{PreviewAlert();};
        pages.Add((play,4));
        var quests=QuestOptions(form,211);
        pages.Add((quests.tracking,5));
        pages.Add((quests.icons,5));
        PanelCheck KindSwitch(string title,int x,int y,bool on){
            var control=new PanelCheck{Text=title,AccessibleDescription="",Checked=on,Bounds=new(x,y,224,45)};
            form.Controls.Add(control);
            pages.Add((control,5));
            return control;
        }
        var story=KindSwitch("Regular quests",32,386,setup.StoryIcons);
        var daily=KindSwitch("Dailies",284,386,setup.DailyIcons);
        var weekly=KindSwitch("Weeklies",32,431,setup.WeeklyIcons);
        var monthly=KindSwitch("Monthlies",284,431,setup.MonthlyIcons);
        void SyncKinds(){
            story.Enabled=daily.Enabled=weekly.Enabled=monthly.Enabled=quests.tracking.Checked && quests.icons.Checked;
            form.Invalidate();
        }
        quests.tracking.CheckedChanged+=delegate{SyncKinds();};
        quests.icons.CheckedChanged+=delegate{SyncKinds();};
        SyncKinds();
        var back=ReportButton(form,editing?"Cancel":"Back",580,548,130);
        var next=ReportButton(form,"Continue",722,548,186,true);
        foreach(var tab in tabs)tab.Click+=delegate{MoveTo(tabs.IndexOf(tab));};
        form.AcceptButton=next;
        if(editing){back.DialogResult=DialogResult.Cancel;form.CancelButton=back;}
        else back.Click+=delegate{MoveTo(step-1);};
        void MoveTo(int page){
            step=page;
            form.SuspendLayout();
            form.AutoScrollPosition=Point.Empty;
            foreach(var pair in pages)pair.control.Visible=pair.page==step;
            for(int i=0;i<tabs.Count;i++){tabs[i].Active=i==step;tabs[i].Invalidate();}
            back.Visible=editing || step>0;
            next.Text=editing?"Save changes":step==SetupPages.Length-1?"Save settings":"Continue";
            form.ResumeLayout();
            if(form.Visible)tabs[step].Focus();
            form.Invalidate();
        }
        next.Click+=delegate{
            if(!editing && step<SetupPages.Length-1){MoveTo(step+1);return;}
            if(!professions.Any(b=>b.Checked)){MoveTo(2);return;}
            try{
                var options=new SetupOptions{
                    Seen=Tour,ContainerPrices=containers.Checked,Hover=hovering.Checked,Gains=gains.Checked,
                    IndividualPrices=individual.Checked,
                    QuestsIntroduced=true,QuestTracking=quests.tracking.Checked,QuestIcons=quests.icons.Checked,
                    StoryIcons=story.Checked,DailyIcons=daily.Checked,WeeklyIcons=weekly.Checked,MonthlyIcons=monthly.Checked,
                    InventoryPricesIntroduced=true,InventoryPrices=bag.Checked,InventoryPriceSize=sizeIndex,InventoryPriceStyle=styleIndex,
                    RecipeKey=book.Checked,Recipes=hints.Checked,WishlistMarks=stars.Checked,Shortcuts=shortcuts.Checked,
                    Hidden=professions.Where(b=>!b.Checked).Select(b=>b.Text).ToArray(),
                    MyStash=storage.Checked,Market=marketData.Checked,TradeKey=trade.Checked,BidHints=bids.Checked,
                    AutoStart=startRaid.Checked,AutoEnd=endRaid.Checked,MatchAlerts=alerts.Checked,Sound=sound.Checked
                };
                if(preferencesPath!=null)SetupStore.Save(preferencesPath,options);
                else{
                    SaveWelcome(SetupPath,options,StylePath,hud.style,mode,ApplyStyle,
                        editing && selectedProfile!=ActiveTraderProfile?()=>SwitchTraderProfile(selectedProfile):null,
                        ()=>ApplyPreferences(options,mode,editing));
                }
                form.DialogResult=DialogResult.OK;
            }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){
                MessageBox.Show(form,ex.Message,"Could not save preferences");
            }
        };
        var art=PriceLayer.Example(true);
        var plain=PriceLayer.Example(false);
        // The guide artwork shows nine units worth 27c and six worth 90c.
        // Leave the single item and the 128c total untouched.
        var units=new Bitmap(plain);
        using(var g=Graphics.FromImage(units)){
            PriceLayer.ItemBar(g,new(104,267,108,33),3,false,true,20);
            PriceLayer.ItemBar(g,new(217,268,106,30),15,false,true,20);
        }
        var alert=new Bitmap(408,160);
        using(var toast=new MatchToast("Match found","Your expedition is launching.",Icon,()=>false))
            toast.DrawToBitmap(alert,new Rectangle(Point.Empty,alert.Size));
        var example=new Bitmap(552,60);
        void PaintBid(){
            using var g=Graphics.FromImage(example);
            DrawBid(g,new(Point.Empty,example.Size),new Bid("Jacques Folly Key",41000,3,
                DateTimeOffset.Now.AddDays(1),DateTimeOffset.Now),3,8212,trade.Checked);
        }
        PaintBid();
        trade.CheckedChanged+=delegate{PaintBid();};
        form.Disposed+=delegate{art.Dispose();plain.Dispose();units.Dispose();alert.Dispose();example.Dispose();};
        string[] titles={"Choose what you see","Crafting tools","Choose your professions","Market tools","Raid tracking","Quest tracking"};
        string[] notes={"Use the English game UI for item recognition.","Crafting stays available in the launcher with F6 off.",
            "Only selected professions appear in the book and recipe hints.",
            "Compare offers with the vendor before selling.","Open Tab or a loot panel after spawning to start tracking.",
            "Choose how Buddy helps you find quest items."};
        form.Paint+=(_,e)=>{
            var g=e.Graphics;
            g.TranslateTransform(form.AutoScrollPosition.X,form.AutoScrollPosition.Y);
            AtlasTitle(g,editing?"Preferences":returning?"Welcome back to HUNGER Buddy":"Welcome to HUNGER Buddy",new(32,13,650,48),28);
            DashText(g,editing?"SETTINGS":"STEP   "+(step+1)+"   /   "+tabs.Count,new(790,18,118,36),14,BookAccent,true,true);
            AtlasTitle(g,titles[step],new(32,140,600,36),24);
            DashText(g,notes[step],new(32,178,step==2?700:490,24),15,AtlasSoft);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,32,527,908,527);
            string status=editing?"Save applies changes across all tabs.":"You can change these choices later in Settings.";
            if(step==5){
                DrawQuestGuide(g,146,compact:true);
                status=story.Enabled?"Applies to active and future quests in loot, inventory and stash.":
                    "Enable tracking and quest item icons to use these filters.";
            }else if(step==2){
                int n=professions.Count(b=>b.Checked);
                DashText(g,n==0?"Select at least one profession to continue.":n+" of "+jobs.Length+" professions selected",
                    new(32,489,640,26),15,BookAccent,true);
            }else{
                DashBox(g,new(536,146,372,359),AtlasRail,AtlasRule,4);
                void Line(string text,int y,bool title=false)=>DashText(g,text,new(544,y,356,28),title?16:14,title?BookAccent:AtlasSoft,title,true);
                if(step==0){
                    if(bag.Checked)InventoryLayer.Example(g,sizeIndex,styleIndex,new Rectangle(808,454,88,38));
                    DashText(g,"Price display",new(32,404,209,26),16,AtlasPaper,true);
                    DashText(g,"Hover, loot and inventory",new(32,431,209,26),14,AtlasSoft);
                    g.DrawLine(rule,32,458,507,458);
                }
                if(step<=1){
                    bool show=step==1 && hovering.Checked && hints.Checked;
                    if(show)g.DrawImage(art,new Rectangle(610,158,224,299));
                    else{
                        var areaBox=step==0 ? new Rectangle(579,191,286,186) : new Rectangle(552,192,340,227);
                        g.DrawImage(step==0 && individual.Checked?units:plain,areaBox,new Rectangle(0,0,540,360),GraphicsUnit.Pixel);
                        Line("Ctrl + F9   ·   Toggle overlay",step==0?153:422,true);
                    }
                    if(step==1)Line(show?"Example   ·   Recipe hints":"Example   ·   Loot display",465);
                    if(step==1 && !hovering.Checked && hints.Checked)status="Enable Hover prices in Overlay to see recipe hints.";
                }else if(step==3){
                    Line("Jacques Folly Key",190,true);
                    Line("Example   ·   Vendor value",229);
                    AtlasMoney(g,8212,new(674,263,150,34),21);
                    if(marketData.Checked && bids.Checked)g.DrawImage(example,new Rectangle(548,321,348,38));
                    else Line(marketData.Checked?"Bid hints off":"Market data off",321);
                    if(editing)Line("Separate history and ranks per profile.",365);
                    else{
                        Line(trade.Checked && marketData.Checked?"F7   ·   View offers in game":"F7 shortcut off",393,true);
                        Line("Companion opens in your browser.",421);
                    }
                    if(!marketData.Checked)status="Market data is off. F7 and bid hints are paused.";
                    else if(!hovering.Checked && bids.Checked)status="Enable Hover prices in Overlay to see bid hints.";
                }else{
                    Line("Match alert preview",178,true);
                    g.DrawImage(alert,new Rectangle(552,229,340,133));
                    Line(sound.Checked?"Sound on":"Silent",380);
                    if(!startRaid.Checked && alerts.Checked)status="Match alerts need Auto raid start.";
                    else if(!alerts.Checked)status="Match alerts and their sound are paused.";
                }
            }
            if(mode<0 && step!=2 && step!=5)status="In-game overlay off. Press Ctrl + F9 to turn it back on.";
            if(step==0 && !editing && !returning){
                DashBox(g,new(32,533,536,60),Color.FromArgb(54,42,26),BookAccent,4);
                DashText(g,"Set HUNGER to Windowed Fullscreen (Borderless).",new(44,537,510,24),15,BookAccent,true);
                DashText(g,"In exclusive fullscreen, F6–F8 may freeze or crash the game.",new(44,562,510,24),14,AtlasPaper);
            }else DashText(g,status,new(32,548,536,38),14,AtlasSoft);
        };
        MoveTo(step);
        return form;
    }
}
