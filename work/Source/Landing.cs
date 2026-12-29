// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

partial class Loot {
    const int LandingCapacity=6;
    static readonly Lazy<Dictionary<string,Bitmap>> LandingPortraits=new(()=>{
        var portraits=new Dictionary<string,Bitmap>(StringComparer.Ordinal);
        foreach(string hero in CharacterRoster){
            using var stream=Resource("character-"+hero);
            using var source=Image.FromStream(stream);
            portraits.Add(hero,new Bitmap(source));
        }
        return portraits;
    });
    static readonly Color LandingPanel=Color.FromArgb(32,31,28), LandingEdge=Color.FromArgb(73,65,54),
        LandingRule=Color.FromArgb(61,56,48), LandingAccent=Color.FromArgb(240,190,115);
    static readonly Font LandingHeading=UiFont.Pixels(22,UiFont.Weight.Bold),
        LandingItem=UiFont.Pixels(16,UiFont.Weight.Bold),
        LandingCopy=UiFont.Pixels(14);
    static readonly (string Title,string Detail)[] LandingNotes={
        ("Refreshed Overview","Clearer hero cards and prompts."),
        ("Shop offers","Search shops by item and rank."),
        ("Safer saves","Retry pending saves across raids.")
    };
    static readonly (string Version,(string Heading,string Detail)[] Entries)[] LandingReleaseNotes={
        ("RC196",[
            ("Shop offers","Open Traders → Shop offers to browse 19 traders. Enable Community prices in Settings → Trading Post. Sharing your own prices is optional."),
            ("","Choose Reputation 1–4 and press Ctrl+F to find an item across shops. Esc clears the search. Use Tab and the arrow keys to navigate."),
            ("","Compare prices, icons, badges and report counts. Hover for full item names. Quantities are unknown and more items may be available."),
            ("","Portraits are sorted by reset time. Saved offers, unknown timers and resets without confirmed offers at your rank are labeled separately."),
            ("","Timers update only the digits. Changing rank keeps your scroll position. Price updates preserve the selected item and badge when available. Switching traders clears the previous offers."),
            ("Overview","Switch heroes from the sidebar between raids. Use + to add a hero or … to see the full roster. Character tools and traders are grouped separately. Shop offers shows the next known reset for your selected reputation."),
            ("","Add and remove prompts show the hero and action. Keyboard focus, screen reader prompts, patch notes and Discord and Ko-fi links are clearer."),
            ("","A bundled Inter-based font improves readability in the launcher, prices, tooltips and report images."),
            ("Profiles and saves","Buddy protects the active character folder and asks you to restore missing profiles instead of starting empty."),
            ("","Switching heroes retries locked stash saves and protects the last complete scan. Rescan invalid data before switching."),
            ("","Raid details and playtime retry separately for each raid, even after another begins. Report images stay with the right raid. Removed reports stay deleted."),
            ("","Pending saves can block switching. Buddy retries on exit, but unsaved changes can be lost if files stay locked."),
            ("Updates","Catalogs use lossless compression. Packages now allow 128 MiB each for the ZIP and executable. Before RC139, use the manual ZIP install to avoid the old 32 MiB limit.")
        ]),
        ("RC195",[
            ("Overview","Overview opens first with character portraits, patch notes and community links."),
            ("","Your first hero keeps your previous Buddy data. Each hero has a separate stash, crafting plans and raid history."),
            ("Switching characters","Switch between raids before opening your stash. Buddy restarts automatically and HUNGER stays open."),
            ("","Use the X on a portrait to remove a hero. Buddy keeps the old data for recovery, and re-adding the hero starts empty."),
            ("Reminders and reports","An in-game reminder asks you to choose a hero in Buddy before tracking starts."),
            ("","Fixed a View report button that stayed on Overview after a raid.")
        ])
    };

    readonly List<Control> landingControls=new();
    readonly Label[] landingNoteNames=new Label[LandingNotes.Length], landingNoteDetails=new Label[LandingNotes.Length];
    readonly LandingRosterButton[] landingSlots=new LandingRosterButton[LandingCapacity],
        landingRemoveSlots=new LandingRosterButton[LandingCapacity];
    Label landingRosterHeading, landingRosterHint, landingNotesHeading, landingVersion, landingCommunityHeading;
    LandingNotesButton landingNotesButton,landingBack;
    int landingPickerSlot=-1;
    LandingNotesWindow landingNotesWindow;
    LandingButton landingDiscord, landingCoffee;
    Rectangle landingRoster, landingNotesCard, landingCommunityCard;


    void BuildLanding(){
        T Add<T>(T control) where T:Control {
            control.Hide();
            landingControls.Add(control);
            Controls.Add(control);
            return control;
        }
        Label Caption(string text,Font font,Color ink,ContentAlignment align=ContentAlignment.MiddleLeft) =>
            Add(new Label { Text=text, Font=font, ForeColor=ink, BackColor=LandingPanel, UseMnemonic=false, TextAlign=align });

        landingRosterHeading=Caption("Characters",LandingHeading,AtlasPaper);
        landingRosterHint=Caption("",LandingCopy,AtlasSoft);
        landingBack=Add(new LandingNotesButton("Back","Back to character slots"));
        landingBack.BackColor=AtlasInk;
        landingBack.Click+=(_,_)=>CloseLandingPicker();
        for(int i=0;i<LandingCapacity;i++){
            int slot=i;
            landingSlots[i]=Add(new LandingRosterButton());
            landingSlots[i].Click+=(_,_)=>OpenLandingSlot(slot);
            landingRemoveSlots[i]=Add(new LandingRosterButton(remove:true));
            landingRemoveSlots[i].Click+=(_,_)=>RemoveLandingCharacter(slot);
        }

        landingNotesHeading=Caption("Patch notes",LandingHeading,AtlasPaper);
        string version=Application.ProductVersion;
        int rc=version.IndexOf("-rc.",StringComparison.Ordinal);
        if(rc>=0)version="RC"+version[(rc+4)..].Split('+')[0];
        landingVersion=Caption(version,LandingCopy,LandingAccent,ContentAlignment.MiddleCenter);
        landingVersion.BackColor=LandingVersionFill;
        landingNotesButton=Add(new LandingNotesButton("View all ↗","View all patch notes in a new window"));
        landingNotesButton.Click+=(_,_)=>OpenLandingNotes();
        for(int i=0;i<LandingNotes.Length;i++){
            landingNoteNames[i]=Caption(LandingNotes[i].Title,LandingItem,AtlasPaper);
            landingNoteDetails[i]=Caption(LandingNotes[i].Detail,LandingCopy,AtlasSoft);
        }

        landingCommunityHeading=Caption("Community",LandingHeading,AtlasPaper);
        landingDiscord=Add(new LandingButton(LandingAction.Discord,"Join Discord","Get help and share feedback"));
        landingCoffee=Add(new LandingButton(LandingAction.Coffee,"Support on Ko-fi","Buy Wigbolt a coffee"));
        landingDiscord.Click+=(_,_)=>OpenLink(CommunityInvite,"Join Discord");
        landingCoffee.Click+=(_,_)=>OpenLink(KoFiUrl,"Ko-fi");
        dashTips.SetToolTip(landingDiscord,CommunityInvite);
        dashTips.SetToolTip(landingCoffee,KoFiUrl);
    }

    void OpenLandingSlot(int slot){
        string hero=landingSlots[slot].Hero;
        if(hero.Length==0){
            if(!CanChangeCharacter())return;
            landingPickerSlot=slot;
            LayoutHome();
            landingSlots[0].Focus();
            return;
        }
        ChooseCharacter(hero);
        if(!IsDisposed && !Disposing && ActiveCharacterName==hero && landingPickerSlot>=0)
            CloseLandingPicker(Array.IndexOf(CharacterNames,hero));
    }

    void CloseLandingPicker(int focus=-1){
        int slot=focus<0?landingPickerSlot:focus;
        landingPickerSlot=-1;
        LayoutHome();
        if(slot>=0)landingSlots[slot].Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
        if(keyData==Keys.Escape && landingPickerSlot>=0 && page==OverviewPage && !developerMode){
            CloseLandingPicker();
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }

    void RemoveLandingCharacter(int slot){
        string hero=landingRemoveSlots[slot].Hero;
        if(hero.Length==0)return;
        DeleteCharacter(hero);
        if(!IsDisposed && !Disposing && Array.IndexOf(CharacterNames,hero)<0)landingSlots[slot].Focus();
    }

    void LayoutLanding(bool visible){
        if(!visible){
            landingPickerSlot=-1;
            foreach(var control in landingControls)control.Hide();
            return;
        }

        int height=ClientSize.Height-46, width=AtlasWidth;
        int top=Math.Clamp(height/32+2,18,28), gap=Math.Clamp(height/40+3,16,24);
        bool twoRows=height>=760 && height>width*1.15;
        int rosterHeight=twoRows?Math.Min(height-370,width+62):Math.Clamp(height*49/100-12,220,414);
        landingRoster=new(AtlasLeft,top,width,rosterHeight);

        int cardTop=landingRoster.Bottom+gap;
        int cardHeight=Math.Clamp(height-cardTop-Math.Clamp(height/20-8,16,34),0,360);
        int communityWidth=Math.Clamp(width*37/100,222,344);
        landingNotesCard=new(AtlasLeft,cardTop,width-communityWidth-gap,cardHeight);
        landingCommunityCard=new(landingNotesCard.Right+gap,cardTop,communityWidth,cardHeight);

        int inset=width<750?13:22;
        LayoutLandingRoster(twoRows);
        LayoutLandingNotes(inset);

        int communityLeft=landingCommunityCard.Left+inset;
        landingCommunityHeading.SetBounds(communityLeft,cardTop+11,communityWidth-2*inset,39);
        int linkTop=cardTop+65, linkGap=Math.Clamp(cardHeight/20,11,16);
        int linkHeight=(cardHeight-65-inset-linkGap)/2;
        landingDiscord.SetBounds(communityLeft,linkTop,communityWidth-2*inset,linkHeight);
        landingCoffee.SetBounds(communityLeft,linkTop+linkHeight+linkGap,communityWidth-2*inset,linkHeight);
        landingCommunityHeading.Show();
        landingDiscord.Show();
        landingCoffee.Show();
    }

    void LayoutLandingNotes(int inset){
        var r=landingNotesCard;
        int left=r.Left+inset, width=r.Width-2*inset;
        int versionWidth=landingVersion.GetPreferredSize(Size.Empty).Width+12;
        int headingWidth=landingNotesHeading.GetPreferredSize(Size.Empty).Width;
        landingNotesHeading.SetBounds(left,r.Top+11,headingWidth,39);
        landingVersion.SetBounds(landingNotesHeading.Right+10,r.Top+16,versionWidth,30);
        landingNotesButton.SetBounds(r.Right-inset-88,r.Top+15,88,32);
        landingNotesHeading.Show();
        landingVersion.Show();
        landingNotesButton.Show();

        int bodyTop=r.Top+54, noteStep=(r.Height-62)/LandingNotes.Length;
        int iconIndent=r.Width<420?31:50;
        for(int i=0;i<LandingNotes.Length;i++){
            int y=bodyTop+i*noteStep+(noteStep-44)/2;
            landingNoteNames[i].SetBounds(left+iconIndent,y,width-iconIndent,22);
            landingNoteDetails[i].SetBounds(left+iconIndent,y+22,width-iconIndent,22);
            landingNoteNames[i].Show();
            landingNoteDetails[i].Show();
        }
    }

    void LayoutLandingRoster(bool twoRows){
        var r=landingRoster;
        var saved=CharacterNames;
        bool picker=landingPickerSlot>=0;
        var heroes=picker?CharacterRoster.Except(saved).ToArray():saved;
        landingRosterHeading.Text=picker?"Choose a character":"Characters";
        landingRosterHint.Text=picker?"Select a portrait to add a hero.":NeedsCharacter?
            "Click + to add your first character and start tracking.":"Switch before opening your stash in game.";
        landingRosterHeading.BackColor=landingRosterHint.BackColor=AtlasInk;
        int textWidth=r.Width-(picker?220:128);
        landingRosterHeading.SetBounds(r.Left,r.Top-4,textWidth,32);
        landingRosterHint.SetBounds(r.Left,r.Top+28,textWidth,22);
        landingRosterHeading.Show();
        landingRosterHint.Show();
        landingBack.SetBounds(r.Right-210,r.Top,80,32);
        landingBack.Visible=picker;

        int gap=r.Width<750?8:12;
        int columns=twoRows?LandingCapacity/2:LandingCapacity;
        int rowWidth=r.Width-(columns-1)*gap;
        int top=r.Top+62;
        int height=twoRows?(r.Bottom-top-gap)/2:r.Bottom-top;
        for(int i=0;i<LandingCapacity;i++){
            int column=i%columns;
            int x=r.Left+rowWidth*column/columns+gap*column;
            int y=top+i/columns*(height+gap);
            int width=rowWidth*(column+1)/columns-rowWidth*column/columns;
            string hero=i<heroes.Length?heroes[i]:"";
            bool assigned=!picker && hero.Length>0;
            var slot=landingSlots[i];
            slot.Configure(hero,assigned,assigned && hero==ActiveCharacterName);
            slot.SetBounds(x,y,width,height);
            slot.Visible=!picker || hero.Length>0;

            var remove=landingRemoveSlots[i];
            remove.Configure(hero,assigned,false);
            remove.SetBounds(x+width-32,y+6,26,26);
            remove.Visible=assigned;
            if(remove.Visible)remove.BringToFront();
            dashTips.SetToolTip(remove,remove.Visible?"Remove "+hero:null);
        }
    }

    static void DrawHeroImage(Graphics g,Rectangle bounds,string hero){
        var portrait=LandingPortraits.Value[hero];
        int sw=Math.Min(portrait.Width,portrait.Height*bounds.Width/bounds.Height);
        int sh=Math.Min(portrait.Height,portrait.Width*bounds.Height/bounds.Width);
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.DrawImage(portrait,bounds,new Rectangle((portrait.Width-sw)/2,(portrait.Height-sh)/10,sw,sh),GraphicsUnit.Pixel);
    }

    void DrawLanding(Graphics g){
        if(landingRoster.IsEmpty)return;
        DashBox(g,landingNotesCard,LandingPanel,LandingEdge,7);
        DashBox(g,landingCommunityCard,LandingPanel,LandingEdge,7);
        var badge=landingVersion.Bounds;
        badge.Inflate(3,1);
        DashBox(g,badge,LandingVersionFill,Color.FromArgb(111,86,52),6);
        using var rule=new Pen(LandingRule);
        int x=landingNotesHeading.Left;
        int step=(landingNotesCard.Height-62)/LandingNotes.Length;
        for(int i=0;i<LandingNotes.Length;i++){
            int y=landingNotesCard.Top+54+i*step;
            if(i>0)g.DrawLine(rule,x,y,landingNotesButton.Right,y);
            DrawNoteIcon(g,i,x,y+step/2,landingNotesCard.Width<420);
        }
    }

    static readonly Color LandingVersionFill=Color.FromArgb(59,47,32);
    static void DrawNoteIcon(Graphics g,int index,int x,int center,bool compact){
        var state=g.Save();
        if(!compact)DashBox(g,new Rectangle(x,center-18,36,36),LandingVersionFill,LandingEdge,8);
        g.TranslateTransform(x+(compact?11:18),center);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var pen=new Pen(LandingAccent,1.65f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        if(index==0){
            g.DrawEllipse(pen,-4,-9,8,8);
            g.DrawArc(pen,-8,2,16,13,180,180);
        }else if(index==1){
            g.DrawArc(pen,-4,-9,8,9,180,180);
            g.DrawLines(pen,new Point[]{new(-7,-4),new(7,-4),new(8,8),new(-8,8),new(-7,-4)});
        }else{
            g.DrawEllipse(pen,-9,-9,18,18);
            g.DrawLines(pen,new Point[]{new(-4,0),new(-1,3),new(5,-3)});
        }
        g.Restore(state);
    }

    enum LandingAction { Discord, Coffee }

    abstract class LandingControl:Button {
        protected bool Hot=>ClientRectangle.Contains(PointToClient(Cursor.Position));

        protected LandingControl(){
            DoubleBuffered=true;
            FlatStyle=FlatStyle.Flat;
            FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;
            UseMnemonic=false;
        }

        protected void DrawFocus(Graphics g){
            if(!Focused || !ShowFocusCues)return;
            using var focus=new Pen(LandingAccent,2);
            g.DrawRectangle(focus,3,3,Width-7,Height-7);
        }

        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }

    sealed class LandingNotesButton:LandingControl {
        public LandingNotesButton(string text,string name=null){
            BackColor=LandingPanel;
            Text=text;
            AccessibleName=name??text;
        }

        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.Clear(BackColor);
            PaintLauncherButton(e.Graphics,ClientRectangle,Text,Hot,Enabled,false);
            DrawFocus(e.Graphics);
        }
    }

    sealed class LandingRosterButton:LandingControl {
        readonly bool remove;
        bool active,saved;
        public string Hero{get;private set;}="";

        public LandingRosterButton(bool remove=false){
            this.remove=remove;
            if(!remove)Text=AccessibleName="Add character";
        }

        public void Configure(string hero,bool saved,bool active){
            if(Hero==hero && this.active==active && this.saved==saved)return;
            Hero=hero;
            this.active=active;
            this.saved=saved;
            Text=remove?"Remove "+hero:hero.Length==0?"Add character":hero;
            AccessibleName=remove || hero.Length==0?Text:active?hero+", active character":(saved?"Switch to ":"Add ")+hero;
            Cursor=active?Cursors.Default:Cursors.Hand;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var r=ClientRectangle;
            if(remove){
                g.Clear(AtlasRail);
                DrawRemove(g,r,Hot);
                DrawFocus(g);
            }else if(Hero.Length>0){
                DrawPortrait(g,r,Focused && ShowFocusCues);
            }else{
                DrawEmpty(g,r,Focused && ShowFocusCues);
            }
        }

        void DrawEmpty(Graphics g,Rectangle r,bool keyboardFocus){
            bool hot=Hot || keyboardFocus;
            using var shade=new LinearGradientBrush(r,hot?LandingVersionFill:Color.FromArgb(46,44,40),LandingPanel,90f);
            g.FillRectangle(shade,r);
            using var edge=new Pen(hot?LandingAccent:LandingEdge,keyboardFocus?3:1){Alignment=PenAlignment.Inset};
            g.DrawRectangle(edge,0,0,r.Width-1,r.Height-1);
            int x=r.Width/2,y=r.Height/2,radius=Math.Clamp(r.Width/5,16,23);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var center=new SolidBrush(hot?LandingVersionFill:LandingPanel);
            using var ring=new Pen(hot?LandingAccent:Color.FromArgb(111,91,62));
            using var plus=new Pen(hot?LandingAccent:AtlasSoft,2){StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.FillEllipse(center,x-radius,y-radius,radius*2,radius*2);
            g.DrawEllipse(ring,x-radius,y-radius,radius*2,radius*2);
            g.DrawLine(plus,x-6,y,x+6,y);
            g.DrawLine(plus,x,y-6,x,y+6);
        }

        void DrawPortrait(Graphics g,Rectangle r,bool keyboardFocus){
            bool hot=Hot || keyboardFocus;
            bool compact=r.Width<122 || r.Height<200;
            DrawHeroImage(g,r,Hero);
            int dim=saved || hot?0:80;

            using var shade=new LinearGradientBrush(r,Color.FromArgb(dim,18,17,15),Color.FromArgb(255,18,17,15),90f);
            shade.Blend=new Blend { Positions=new[]{0f,.4f,.82f,1f}, Factors=new[]{0f,0f,.79f,1f} };
            g.FillRectangle(shade,r);
            Color edge=active || hot?LandingAccent:LandingEdge;
            using var border=new Pen(edge,keyboardFocus?3:active?2:1){Alignment=PenAlignment.Inset};
            g.DrawRectangle(border,0,0,r.Width-1,r.Height-1);

            int baseY=r.Bottom-(compact?25:35);
            AtlasText(g,Hero,new(2,baseY-(compact?23:30),r.Width-4,compact?23:28),
                compact?16:21,active?LandingAccent:AtlasPaper,true);
            string label=active?"Active":saved?"Switch":"+  Add";
            Color ink=active || hot?LandingAccent:AtlasSoft;
            DashText(g,label,new(1,baseY,r.Width-2,20),compact?12:14,ink,true,true);
            // Capture tools can paint overlapping sibling controls in reverse order.
            if(saved)DrawRemove(g,new(r.Width-32,6,26,26),false);
        }

        static void DrawRemove(Graphics g,Rectangle bounds,bool hot){
            DashBox(g,bounds,hot?Color.FromArgb(78,48,41):Color.FromArgb(31,28,25),
                hot?Color.FromArgb(219,156,139):Color.FromArgb(88,78,66));
            using var cross=new Pen(hot?Color.FromArgb(255,222,213):AtlasSoft,1.4f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int x=bounds.X,y=bounds.Y;
            g.DrawLine(cross,x+9,y+9,x+16,y+16);
            g.DrawLine(cross,x+16,y+9,x+9,y+16);
        }
    }

    sealed class LandingButton:LandingControl {
        readonly LandingAction action;
        readonly string detail;

        public LandingButton(LandingAction action,string title,string detail){
            this.action=action;
            this.detail=detail;
            Text=AccessibleName=title;
            AccessibleDescription=detail;
        }

        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var r=ClientRectangle;
            bool hot=Hot, discordAction=action==LandingAction.Discord;
            Color accent=discordAction?Color.FromArgb(177,185,255):LandingAccent;
            g.Clear(LandingPanel);
            Color fill=discordAction
                ?hot?Color.FromArgb(61,65,101):Color.FromArgb(42,45,68)
                :hot?Color.FromArgb(78,56,35):Color.FromArgb(54,43,31);
            Color edge=discordAction?Color.FromArgb(78,84,133):Color.FromArgb(109,83,50);
            DashBox(g,r,fill,hot?accent:edge,7);
            bool compact=r.Width<256;
            int icon=compact?10:17, left=compact?41:64;
            int middle=r.Height/2;
            var state=g.Save();
            g.TranslateTransform(icon,middle-(compact?11:16));
            if(!compact)g.ScaleTransform(1.45f,1.45f);
            DrawLandingIcon(g,action,0,0,accent);
            g.Restore(state);
            AtlasText(g,Text,new(left,middle-24,r.Width-left-26,26),compact?14:17,AtlasPaper);
            string sub=compact && discordAction?"Chat and get help":detail;
            DashText(g,sub,new(left,middle+2,r.Width-left-6,21),compact?12:13,accent);

            using var arrow=new Pen(accent,1.7f);
            int x=r.Right-(compact?20:27),y=middle-15;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawLine(arrow,x,y+9,x+9,y);
            g.DrawLines(arrow,new Point[]{new(x+1,y),new(x+9,y),new(x+9,y+8)});
            DrawFocus(g);
        }
    }

    static void DrawLandingIcon(Graphics g,LandingAction action,int x,int y,Color ink){
        var state=g.Save();
        g.TranslateTransform(x,y);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var stroke=new Pen(ink,1.6f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        switch(action){
            case LandingAction.Discord:
                using(var mark=new GraphicsPath()){
                    mark.AddBezier(1,16,1,11,3,6,5,5);
                    mark.AddLines(new Point[]{new(8,4),new(9,6),new(13,6),new(14,4),new(18,5)});
                    mark.AddBezier(18,5,21,8,22,12,22,16);
                    mark.AddLines(new Point[]{new(17,19),new(15,16)});
                    mark.AddBezier(15,16,13,17,9,17,7,16);
                    mark.AddLines(new Point[]{new(5,19),new(1,16)});
                    mark.CloseFigure();
                    mark.AddEllipse(6,9,3.8f,4.4f);
                    mark.AddEllipse(13,9,3.8f,4.4f);
                    using var brush=new SolidBrush(ink);
                    g.FillPath(brush,mark);
                }
                break;
            case LandingAction.Coffee:
                g.DrawArc(stroke,15,6,6,7,-90,164);
                g.DrawLines(stroke,new Point[]{new(3,5),new(16,5),new(16,13),new(14,17),new(5,17),new(3,13),new(3,5)});
                g.DrawLine(stroke,1,20,20,20);
                using(var heart=new GraphicsPath()){
                    heart.AddBezier(9.5f,10,6,6,4,11,9.5f,14);
                    heart.AddBezier(9.5f,14,15,11,13,6,9.5f,10);
                    heart.CloseFigure();
                    using var brush=new SolidBrush(ink);
                    g.FillPath(brush,heart);
                }
                break;
        }
        g.Restore(state);
    }
}
