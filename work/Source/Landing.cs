// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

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
    static readonly Font LandingHeading=new("Palatino Linotype",25,FontStyle.Bold,GraphicsUnit.Pixel),
        LandingItem=new("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel),
        LandingCopy=new("Segoe UI",14,GraphicsUnit.Pixel),
        LandingPortraitName=new("Palatino Linotype",19,FontStyle.Bold,GraphicsUnit.Pixel);
    static readonly (string Title,string Detail)[] LandingNotes={
        ("Character profiles","Keep stash, plans and raids separate per hero."),
        ("Overview and reminder","Pick a hero here. Buddy reminds you in-game."),
        ("Bug fixes · RC194","Misread stacks no longer inflate raid loot.")
    };
    static readonly (string Version,string[] Entries)[] LandingReleaseNotes={
        ("RC195",[
            "Overview opens first with character portraits, patch notes and community links.",
            "Your first hero keeps your previous Buddy data. Each hero has a separate stash, crafting plans and raid history.",
            "Switch between raids before opening your stash. Buddy restarts automatically and HUNGER stays open.",
            "Remove a hero with its X. Buddy keeps the old data for recovery, and re-adding the hero starts empty.",
            "An in-game reminder asks you to choose a hero in Buddy before tracking starts.",
            "Fixed a View report button that stayed on Overview after a raid."
        ]),
        ("RC194",[
            "Starting pouch coins need two matching reads. Loot tracking can start while coins are checked.",
            "A misread stack can no longer become a permanent pickup. If a raid ends during verification, the report uses the last settled inventory and marks the result as partial.",
            "Switching between a container and your inventory keeps unidentified epic keys and unreadable lockbox transfers from changing your haul.",
            "Repeated frames no longer count as separate inventory or stash scans. Item checks include the icon rim.",
            "Trader visits made during history loading stay in comparisons. Buddy retries locked history files and withholds uncertain reputation hints.",
            "Trading Post, Crafting and My Stash match item names regardless of case. Invalid order directions leave the last usable market snapshot in place.",
            "F7 waits for the current scan. Stash refreshes clear old click targets.",
            "Pending stash saves survive busy diagnostic logs. A failed write does not block later jobs."
        ])
    };

    readonly List<Control> landingControls=new();
    readonly Label[] landingNoteNames=new Label[LandingNotes.Length], landingNoteDetails=new Label[LandingNotes.Length];
    readonly LandingRosterButton[] landingSlots=new LandingRosterButton[LandingCapacity],
        landingChoices=new LandingRosterButton[LandingCapacity], landingRemoveSlots=new LandingRosterButton[LandingCapacity];
    Label landingRosterHeading, landingRosterHint, landingNotesHeading, landingVersion, landingCommunityHeading;
    LandingRosterButton landingBack;
    LandingNotesButton landingNotesToggle;
    RichTextBox landingNotesText;
    bool landingNotesExpanded;
    LandingButton landingDiscord, landingCoffee;
    Rectangle landingRoster, landingNotesCard, landingCommunityCard;
    int landingPickerSlot=-1;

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
        landingBack=Add(new LandingRosterButton(LandingRosterAction.Back));
        landingBack.Click+=(_,_)=>CloseLandingPicker();
        for(int i=0;i<LandingCapacity;i++){
            int slot=i;
            landingSlots[i]=Add(new LandingRosterButton(LandingRosterAction.Slot,slot));
            landingSlots[i].Click+=(_,_)=>OpenLandingSlot(slot);
            landingRemoveSlots[i]=Add(new LandingRosterButton(LandingRosterAction.Remove));
            landingRemoveSlots[i].Click+=(_,_)=>RemoveLandingCharacter(slot);
        }
        for(int i=0;i<LandingCapacity;i++){
            var choice=Add(new LandingRosterButton(LandingRosterAction.Choice));
            choice.Click+=(_,_)=>ChooseLandingCharacter(choice.Hero);
            landingChoices[i]=choice;
        }

        landingNotesHeading=Caption("Patch notes",LandingHeading,AtlasPaper);
        string version=Application.ProductVersion;
        int rc=version.IndexOf("-rc.",StringComparison.Ordinal);
        if(rc>=0)version="RC"+version[(rc+4)..].Split('+')[0];
        landingVersion=Caption(version,LandingCopy,AtlasSoft,ContentAlignment.MiddleRight);
        landingNotesToggle=Add(new LandingNotesButton());
        landingNotesToggle.Click+=(_,_)=>ToggleLandingNotes();
        landingNotesText=Add(new RichTextBox {
            AccessibleName="Patch notes for RC195 and RC194", BackColor=LandingPanel, ForeColor=AtlasSoft,
            Font=LandingCopy, BorderStyle=BorderStyle.None, ReadOnly=true, DetectUrls=false,
            ScrollBars=RichTextBoxScrollBars.Vertical, WordWrap=true
        });
        for(int i=0;i<LandingNotes.Length;i++){
            landingNoteNames[i]=Caption(LandingNotes[i].Title,LandingItem,AtlasPaper);
            landingNoteDetails[i]=Caption(LandingNotes[i].Detail,LandingCopy,AtlasSoft);
        }

        landingCommunityHeading=Caption("Community",LandingHeading,AtlasPaper);
        landingDiscord=Add(new LandingButton(LandingAction.Discord,"Join Discord","Chat and get help"));
        landingCoffee=Add(new LandingButton(LandingAction.Coffee,"Buy me a coffee","Support the project"));
        landingDiscord.Click+=(_,_)=>OpenLink(CommunityInvite,"Join Discord");
        landingCoffee.Click+=(_,_)=>OpenLink(KoFiUrl,"Ko-fi");
        dashTips.SetToolTip(landingDiscord,CommunityInvite);
        dashTips.SetToolTip(landingCoffee,KoFiUrl);
    }

    void OpenLandingSlot(int slot){
        string hero=landingSlots[slot].Hero;
        if(hero.Length>0){
            if(hero!=ActiveCharacterName)ChooseCharacter(hero);
            return;
        }
        if(CharacterSwitchBlocked){
            MessageBox.Show(this,"Finish the expedition before changing characters.","Characters",
                MessageBoxButtons.OK,MessageBoxIcon.Information);
            return;
        }
        landingPickerSlot=slot;
        LayoutHome();
        landingChoices[0].Focus();
    }

    void ChooseLandingCharacter(string hero){
        if(hero.Length==0)return;
        ChooseCharacter(hero);
        if(IsDisposed || Disposing || ActiveCharacterName!=hero)return;
        CloseLandingPicker(Array.IndexOf(CharacterNames,hero));
    }

    void RemoveLandingCharacter(int slot){
        string hero=landingRemoveSlots[slot].Hero;
        if(hero.Length==0)return;
        DeleteCharacter(hero);
        if(!IsDisposed && !Disposing && Array.IndexOf(CharacterNames,hero)<0)landingSlots[slot].Focus();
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

    void LayoutLanding(bool visible){
        if(!visible){
            landingPickerSlot=-1;
            foreach(var control in landingControls)control.Hide();
            return;
        }

        int height=ClientSize.Height-46, width=AtlasWidth;
        int top=Math.Clamp(height/32+2,18,28), gap=Math.Clamp(height/40+3,16,24);
        int rosterHeight=Math.Clamp(height*51/100-25,220,414);
        landingRoster=new(AtlasLeft,top,width,rosterHeight);

        int cardTop=landingRoster.Bottom+gap, cardHeight=Math.Max(0,height-cardTop-Math.Clamp(height/20-8,16,34));
        int communityWidth=Math.Clamp(width*37/100,222,344);
        landingNotesCard=new(AtlasLeft,cardTop,width-communityWidth-gap,cardHeight);
        landingCommunityCard=new(landingNotesCard.Right+gap,cardTop,communityWidth,cardHeight);

        int inset=width<750?17:24;
        LayoutLandingRoster(inset);

        LayoutLandingNotes(inset);

        int communityLeft=landingCommunityCard.Left+inset;
        landingCommunityHeading.SetBounds(communityLeft,cardTop+11,communityWidth-2*inset,39);
        int linkTop=cardTop+62, linkGap=Math.Clamp(cardHeight/20,11,16);
        int linkHeight=Math.Clamp((cardHeight-80-linkGap)/2,52,98);
        landingDiscord.SetBounds(communityLeft,linkTop,communityWidth-2*inset,linkHeight);
        landingCoffee.SetBounds(communityLeft,linkTop+linkHeight+linkGap,communityWidth-2*inset,linkHeight);
        landingCommunityHeading.Show();
        landingDiscord.Show();
        landingCoffee.Show();
    }

    void ToggleLandingNotes(){
        landingNotesExpanded=!landingNotesExpanded;
        if(landingNotesExpanded && landingNotesText.TextLength==0){
            void Append(string text,Font font,Color ink,bool bullet=false){
                landingNotesText.Select(landingNotesText.TextLength,0);
                landingNotesText.SelectionFont=font;
                landingNotesText.SelectionColor=ink;
                landingNotesText.SelectionBullet=bullet;
                landingNotesText.AppendText(text+"\n");
            }
            landingNotesText.BulletIndent=11;
            foreach(var (version,entries) in LandingReleaseNotes){
                if(landingNotesText.TextLength>0)Append("",LandingCopy,AtlasSoft);
                Append(version,LandingItem,LandingAccent);
                foreach(string entry in entries)Append(entry,LandingCopy,AtlasSoft,true);
            }
        }
        LayoutHome();
        if(landingNotesExpanded){
            landingNotesText.Select(0,0);
            landingNotesText.ScrollToCaret();
        }
    }

    void LayoutLandingNotes(int inset){
        var r=landingNotesCard;
        int left=r.Left+inset, width=r.Width-2*inset;
        landingNotesHeading.SetBounds(left,r.Top+11,width-159,39);
        landingVersion.SetBounds(r.Right-inset-149,r.Top+14,51,35);
        landingNotesToggle.SetBounds(r.Right-inset-88,r.Top+15,88,32);
        landingNotesToggle.Text=landingNotesExpanded?"Show less":"Show all";
        landingNotesToggle.AccessibleName=landingNotesExpanded?"Show fewer patch notes":"Show all patch notes";
        landingNotesHeading.Show();
        landingVersion.Show();
        landingNotesToggle.Show();

        int bodyTop=r.Top+54, noteStep=(r.Height-62)/LandingNotes.Length;
        for(int i=0;i<LandingNotes.Length;i++){
            int y=bodyTop+i*noteStep+(noteStep-44)/2;
            landingNoteNames[i].SetBounds(left+15,y,width-15,22);
            landingNoteDetails[i].SetBounds(left+15,y+22,width-15,22);
            landingNoteNames[i].Visible=landingNoteDetails[i].Visible=!landingNotesExpanded;
        }
        landingNotesText.SetBounds(left,bodyTop+6,width,r.Bottom-bodyTop-17);
        landingNotesText.Visible=landingNotesExpanded;
    }

    void LayoutLandingRoster(int inset){
        var r=landingRoster;
        bool picker=landingPickerSlot>=0;
        var names=CharacterNames;
        string active=ActiveCharacterName;
        landingRosterHeading.Text=picker?"Choose a character":"Characters";
        landingRosterHint.Text=picker?"Select a portrait to add its character.":NeedsCharacter?
            "Add your first character before opening your stash in game.":"Switch before opening your stash in game.";
        landingRosterHeading.SetBounds(r.Left+inset,r.Top+10,r.Width-inset-224,35);
        landingRosterHint.SetBounds(r.Left+inset,r.Top+45,r.Width-2*inset-120,22);
        landingBack.SetBounds(r.Right-206,r.Top+11,77,32);
        landingRosterHeading.Show();
        landingRosterHint.Show();
        landingBack.Visible=picker;

        int cardGap=r.Width<750?8:12;
        int rowWidth=r.Width-2*inset-(LandingCapacity-1)*cardGap;
        int y=r.Top+76, height=r.Bottom-inset-y;
        var choices=new string[LandingCapacity];
        int available=0;
        if(picker){
            foreach(string hero in CharacterRoster)
                if(Array.IndexOf(names,hero)<0)choices[available++]=hero;
        }
        for(int i=0;i<LandingCapacity;i++){
            int x=r.Left+inset+rowWidth*i/LandingCapacity+cardGap*i;
            int width=rowWidth*(i+1)/LandingCapacity-rowWidth*i/LandingCapacity;
            string hero=i<names.Length?names[i]:"";
            var slot=landingSlots[i];
            slot.Configure(hero,hero.Length>0 && hero==active,i==0 && NeedsCharacter);
            slot.SetBounds(x,y,width,height);
            slot.Visible=!picker;

            var remove=landingRemoveSlots[i];
            remove.Configure(hero);
            remove.SetBounds(x+4,y+4,26,26);
            remove.Visible=!picker && hero.Length>0;
            if(remove.Visible)remove.BringToFront();
            dashTips.SetToolTip(remove,hero.Length>0?"Delete "+hero:null);

            var choice=landingChoices[i];
            choice.Configure(choices[i]??"");
            choice.SetBounds(x,y,width,height);
            choice.Visible=picker && i<available;
        }
    }

    void DrawLanding(Graphics g){
        if(landingRoster.IsEmpty)return;
        DashBox(g,landingRoster,LandingPanel,LandingEdge,5);
        DashBox(g,landingNotesCard,LandingPanel,LandingEdge,5);
        DashBox(g,landingCommunityCard,LandingPanel,LandingEdge,5);
        int inset=landingRoster.Width<750?17:24;
        using var rule=new Pen(LandingRule);
        int x=landingNotesCard.Left+inset, noteTop=landingNotesCard.Top+54;
        if(landingNotesExpanded){
            g.DrawLine(rule,x,noteTop,landingNotesCard.Right-inset,noteTop);
            return;
        }

        using var accent=new SolidBrush(LandingAccent);
        int step=(landingNotesCard.Height-62)/LandingNotes.Length;
        for(int i=0;i<LandingNotes.Length;i++){
            int y=noteTop+i*step;
            g.DrawLine(rule,x,y,landingNotesCard.Right-inset,y);
            int center=landingNoteNames[i].Top+11;
            g.FillPolygon(accent,new Point[]{new(x+3,center-3),new(x+6,center),new(x+3,center+3),new(x,center)});
        }
    }

    enum LandingRosterAction { Slot, Choice, Remove, Back }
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
            using var focus=new Pen(AtlasPaper){DashStyle=DashStyle.Dot};
            g.DrawRectangle(focus,3,3,Width-7,Height-7);
        }

        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }

    sealed class LandingNotesButton:LandingControl {
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.Clear(LandingPanel);
            PaintLauncherButton(e.Graphics,ClientRectangle,Text,Hot,Enabled,false);
            DrawFocus(e.Graphics);
        }
    }

    sealed class LandingRosterButton:LandingControl {
        readonly LandingRosterAction action;
        readonly int index;
        bool active,lead;
        public string Hero{get;private set;}="";

        public LandingRosterButton(LandingRosterAction action,int index=0){
            this.action=action;
            this.index=index;
            Configure("");
        }

        public void Configure(string hero,bool active=false,bool lead=false){
            Hero=hero;
            this.active=active;
            this.lead=lead;
            Text=action switch {
                LandingRosterAction.Back=>"Back",
                LandingRosterAction.Remove=>"Delete "+hero,
                LandingRosterAction.Slot when hero.Length==0=>"Add character",
                _=>hero
            };
            AccessibleName=action switch {
                LandingRosterAction.Back=>"Back to character slots",
                LandingRosterAction.Choice=>"Add "+hero,
                LandingRosterAction.Slot when active=>hero+", active character",
                LandingRosterAction.Slot when hero.Length>0=>"Switch to "+hero,
                LandingRosterAction.Slot=>$"Add character to slot {index+1}",
                _=>Text
            };
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var r=ClientRectangle;
            bool hot=Hot;
            g.Clear(LandingPanel);
            if(action==LandingRosterAction.Back){
                DashBox(g,r,hot?Color.FromArgb(62,51,37):AtlasRail,hot?LandingAccent:LandingEdge);
                AtlasText(g,"‹  Back",r,14,hot?LandingAccent:AtlasPaper,true);
            }else if(action==LandingRosterAction.Remove){
                DrawRemove(g,r,hot);
            }else if(Hero.Length==0){
                DrawEmpty(g,r,hot);
            }else{
                DrawPortrait(g,r,hot);
            }
            DrawFocus(g);
        }

        void DrawEmpty(Graphics g,Rectangle r,bool hot){
            bool emphasized=lead || hot;
            Color fill=emphasized?Color.FromArgb(52,43,32):Color.FromArgb(36,34,30);
            DashBox(g,r,fill,emphasized?LandingAccent:LandingEdge,5);
            int x=r.Width/2, y=r.Height/2-(lead?10:0);
            int radius=Math.Clamp(r.Width/5,14,22);
            using var ring=new Pen(emphasized?LandingAccent:Color.FromArgb(113,101,83));
            using var plus=new Pen(emphasized?LandingAccent:AtlasSoft,1.65f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawEllipse(ring,x-radius,y-radius,2*radius,2*radius);
            g.DrawLine(plus,x-6,y,x+6,y);
            g.DrawLine(plus,x,y-6,x,y+6);
            if(lead)AtlasText(g,Text,new(3,y+radius+7,r.Width-6,21),11,AtlasPaper,true);
        }

        void DrawPortrait(Graphics g,Rectangle r,bool hot){
            Color ink=active?LandingAccent:AtlasPaper;
            Color edge=active || hot?LandingAccent:LandingEdge;
            using var baseFill=new SolidBrush(active?Color.FromArgb(55,43,29):Color.FromArgb(40,37,32));
            g.FillRectangle(baseFill,r);

            const int caption=40;
            var picture=new Rectangle(2,2,r.Width-4,r.Height-caption-2);
            var portrait=LandingPortraits.Value[Hero];
            int sw=Math.Min(portrait.Width,portrait.Height*picture.Width/picture.Height);
            int sh=Math.Min(portrait.Height,portrait.Width*picture.Height/picture.Width);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(portrait,picture,new Rectangle((portrait.Width-sw)/2,(portrait.Height-sh)/6,sw,sh),GraphicsUnit.Pixel);
            using var shade=new LinearGradientBrush(picture,Color.FromArgb(0,23,20,16),Color.FromArgb(172,23,20,16),90f);
            shade.Blend=new Blend { Positions=new[]{0f,.65f,1f}, Factors=new[]{0f,0f,1f} };
            g.FillRectangle(shade,picture);
            using var border=new Pen(edge,active?2:1);
            g.DrawRectangle(border,1,1,r.Width-3,r.Height-3);

            var name=new Rectangle(3,r.Bottom-caption,r.Width-6,active?23:caption);
            TextRenderer.DrawText(g,Hero,LandingPortraitName,name,ink,AtlasFlags|TextFormatFlags.HorizontalCenter);
            if(active)AtlasText(g,"ACTIVE",new(2,r.Bottom-19,r.Width-4,15),10,LandingAccent,true);
            // Window previews can paint overlapping sibling controls in reverse order.
            if(action==LandingRosterAction.Slot)DrawRemove(g,new(4,4,26,26),false);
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
            Color accent=discordAction?Color.FromArgb(200,204,248):LandingAccent;
            g.Clear(LandingPanel);
            Color fill=discordAction
                ?hot?Color.FromArgb(57,60,78):Color.FromArgb(43,45,57)
                :hot?Color.FromArgb(67,51,33):Color.FromArgb(49,42,33);
            Color edge=discordAction?Color.FromArgb(83,88,119):Color.FromArgb(94,73,45);
            DashBox(g,r,fill,hot?accent:edge,5);
            DrawLandingIcon(g,action,12,r.Height/2-11,accent);
            AtlasText(g,Text,new(45,r.Height/2-20,r.Width-65,22),15,AtlasPaper);
            DashText(g,detail,new(45,r.Height/2+3,r.Width-60,18),12,AtlasSoft);

            using var arrow=new Pen(accent,1.35f);
            int x=r.Right-19,y=r.Height/2-4;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawLine(arrow,x,y+7,x+7,y);
            g.DrawLines(arrow,new Point[]{new(x+1,y),new(x+7,y),new(x+7,y+6)});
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
