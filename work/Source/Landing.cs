// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Loot {
    static readonly Lazy<Bitmap> LandingArt = new(() => {
        using var stream = Resource("chateau");
        using var source = Image.FromStream(stream);
        return new Bitmap(source);
    });

    static readonly Color LandingPanel = Color.FromArgb(32,31,28), LandingEdge = Color.FromArgb(73,65,54),
        LandingRule = Color.FromArgb(61,56,48), LandingAccent = Color.FromArgb(240,190,115);
    static readonly Font LandingHeading = new("Palatino Linotype",25,FontStyle.Bold,GraphicsUnit.Pixel),
        LandingItem = new("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel),
        LandingCopy = new("Segoe UI",14,GraphicsUnit.Pixel);
    static readonly (string Title,string Detail)[] LandingNotes = {
        ("Character profiles","Save stash, plans and raids per character."),
        ("New start page","See your active character and links at launch."),
        ("Expeditions","Open the atlas or review your latest session.")
    };

    const string LandingSwitchHint="Switch before opening your stash in game.";

    readonly List<Control> landingControls = new();
    readonly Label[] landingNoteNames = new Label[LandingNotes.Length], landingNoteDetails = new Label[LandingNotes.Length];
    Label landingNotesHeading, landingVersion, landingCommunityHeading;
    LandingButton landingSwitch, landingDiscord, landingCoffee;
    Rectangle landingHero, landingNotesCard, landingCommunityCard;

    void BuildLanding(){
        T Add<T>(T control) where T:Control {
            control.Hide();
            landingControls.Add(control);
            Controls.Add(control);
            return control;
        }
        Label Caption(string text,Font font,Color ink,ContentAlignment align=ContentAlignment.MiddleLeft) =>
            Add(new Label { Text=text, Font=font, ForeColor=ink, BackColor=LandingPanel, UseMnemonic=false, TextAlign=align });

        landingSwitch=Add(new LandingButton(LandingAction.Switch,"Switch character"));
        landingSwitch.Click+=(_,_)=>ManageCharacters();

        landingNotesHeading=Caption("Patch notes",LandingHeading,AtlasPaper);
        landingVersion=Caption("v"+Application.ProductVersion,LandingCopy,AtlasSoft,ContentAlignment.MiddleRight);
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

    void LayoutLanding(bool visible){
        if(!visible){
            foreach(var control in landingControls)control.Hide();
            return;
        }

        int height=ClientSize.Height-46, width=AtlasWidth;
        int top=Math.Clamp(height/32+2,18,28), gap=Math.Clamp(height/40+3,16,24);
        int heroHeight=Math.Clamp(height*51/100-25,220,414);
        landingHero=new(AtlasLeft,top,width,heroHeight);

        int cardTop=landingHero.Bottom+gap, cardHeight=Math.Max(0,height-cardTop-Math.Clamp(height/20-8,16,34));
        int communityWidth=Math.Clamp(width*37/100,222,344);
        landingNotesCard=new(AtlasLeft,cardTop,width-communityWidth-gap,cardHeight);
        landingCommunityCard=new(landingNotesCard.Right+gap,cardTop,communityWidth,cardHeight);

        int heroInset=Math.Clamp(width/22,27,51);
        int heroBodyTop=LandingHeroBodyTop(landingHero);
        landingSwitch.SetBounds(landingHero.Left+heroInset,heroBodyTop+LandingHeroTitleHeight(landingHero)+29,181,43);
        landingSwitch.AccessibleDescription="Active character is "+ActiveCharacterName+". "+LandingSwitchHint;
        dashTips.SetToolTip(landingSwitch,ActiveCharacterName);

        int inset=width<750?17:24;
        int notesLeft=landingNotesCard.Left+inset, notesWidth=landingNotesCard.Width-2*inset;
        landingNotesHeading.SetBounds(notesLeft,cardTop+11,notesWidth-136,39);
        landingVersion.SetBounds(landingNotesCard.Right-inset-133,cardTop+14,133,35);
        int noteTop=cardTop+54, noteStep=(cardHeight-62)/LandingNotes.Length;
        for(int i=0;i<LandingNotes.Length;i++){
            int y=noteTop+i*noteStep+(noteStep-44)/2;
            int textInset=15;
            landingNoteNames[i].SetBounds(notesLeft+textInset,y,notesWidth-textInset,22);
            landingNoteDetails[i].SetBounds(notesLeft+textInset,y+22,notesWidth-textInset,22);
        }

        int communityLeft=landingCommunityCard.Left+inset;
        landingCommunityHeading.SetBounds(communityLeft,cardTop+11,communityWidth-2*inset,39);
        int linkTop=cardTop+62, linkGap=Math.Clamp(cardHeight/20,11,16);
        int linkHeight=Math.Clamp((cardHeight-80-linkGap)/2,52,98);
        landingDiscord.SetBounds(communityLeft,linkTop,communityWidth-2*inset,linkHeight);
        landingCoffee.SetBounds(communityLeft,linkTop+linkHeight+linkGap,communityWidth-2*inset,linkHeight);

        foreach(var control in landingControls)control.Show();
    }

    static int LandingHeroTitleSize(Rectangle hero)=>Math.Clamp(hero.Height/5+2,41,70);
    static int LandingHeroTitleHeight(Rectangle hero)=>LandingHeroTitleSize(hero)+17;
    static int LandingHeroBodyTop(Rectangle hero)=>hero.Top+(hero.Height-LandingHeroTitleHeight(hero)-100)/2;

    void DrawLanding(Graphics g){
        if(landingHero.IsEmpty)return;
        DrawLandingHero(g);

        DashBox(g,landingNotesCard,LandingPanel,LandingEdge,5);
        DashBox(g,landingCommunityCard,LandingPanel,LandingEdge,5);
        int inset=landingHero.Width<750?17:24;
        using var rule=new Pen(LandingRule);
        using var accent=new SolidBrush(LandingAccent);
        int noteTop=landingNotesCard.Top+54, step=(landingNotesCard.Height-62)/LandingNotes.Length;
        for(int i=0;i<LandingNotes.Length;i++){
            int y=noteTop+i*step;
            int x=landingNotesCard.Left+inset;
            g.DrawLine(rule,x,y,landingNotesCard.Right-inset,y);
            int center=landingNoteNames[i].Top+11;
            g.FillPolygon(accent,new Point[]{new(x+3,center-3),new(x+6,center),new(x+3,center+3),new(x,center)});
        }
    }

    void DrawLandingHero(Graphics g){
        var r=landingHero;
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        var art=LandingArt.Value;
        int sourceHeight=Math.Min(art.Height,art.Width*r.Height/r.Width);
        g.DrawImage(art,r,new Rectangle(0,0,art.Width,sourceHeight),GraphicsUnit.Pixel);
        g.Restore(state);

        using var shade=new LinearGradientBrush(r,Color.Black,Color.Transparent,0f);
        shade.InterpolationColors=new ColorBlend {
            Positions=new[]{0f,.19f,.55f,.81f,1f},
            Colors=new[]{LandingShade(252),LandingShade(240),LandingShade(168),LandingShade(33),LandingShade(0)}
        };
        g.FillRectangle(shade,r);
        using var baseFade=new LinearGradientBrush(r,Color.Transparent,Color.Black,90f);
        baseFade.InterpolationColors=new ColorBlend {
            Positions=new[]{0f,.40f,.72f,1f},
            Colors=new[]{LandingShade(0),LandingShade(0),LandingShade(35),LandingShade(211)}
        };
        g.FillRectangle(baseFade,r);

        using var border=new Pen(Color.FromArgb(160,105,87,61));
        g.DrawRectangle(border,r.X,r.Y,r.Width-1,r.Height-1);
        int x=r.Left+Math.Clamp(r.Width/22,27,51), y=LandingHeroBodyTop(r);
        using var rule=new Pen(LandingAccent);
        g.DrawLine(rule,x,y+11,x+16,y+11);
        AtlasLabel(g,"ACTIVE CHARACTER",new(x+25,y,196,22),12,LandingAccent,2f);

        string name=ActiveCharacterName;
        int titleWidth=r.Width*5/8-(x-r.Left);
        var title=new Rectangle(x-2,y+22,titleWidth,LandingHeroTitleHeight(r));
        DashText(g,LandingSwitchHint,new(x,landingSwitch.Bottom+8,titleWidth,20),13,AtlasSoft);
        for(int size=LandingHeroTitleSize(r);;size-=2){
            using var font=new Font("Palatino Linotype",size,FontStyle.Bold,GraphicsUnit.Pixel);
            if(size<=32 || TextRenderer.MeasureText(g,name,font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width<=titleWidth-5){
                TextRenderer.DrawText(g,name,font,title,AtlasPaper,AtlasFlags);
                break;
            }
        }
    }

    static Color LandingShade(int alpha)=>Color.FromArgb(alpha,19,17,14);
    enum LandingAction { Switch, Discord, Coffee }

    sealed class LandingButton:Button {
        readonly LandingAction action;
        readonly string detail;

        public LandingButton(LandingAction action,string title,string detail=""){
            this.action=action;
            this.detail=detail;
            Text=AccessibleName=title;
            AccessibleDescription=detail;
            DoubleBuffered=true;
            FlatStyle=FlatStyle.Flat;
            FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;
            UseMnemonic=false;
        }

        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}

        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var r=ClientRectangle;
            bool hot=ClientRectangle.Contains(PointToClient(Cursor.Position));
            bool primary=action==LandingAction.Switch, discordAction=action==LandingAction.Discord;
            Color accent=discordAction?Color.FromArgb(200,204,248):LandingAccent;
            if(primary){
                using var gold=new LinearGradientBrush(r,hot?Color.FromArgb(255,221,157):Color.FromArgb(246,204,136),
                    hot?Color.FromArgb(248,191,107):Color.FromArgb(223,163,85),90f);
                g.FillRectangle(gold,r);
                using var edge=new Pen(Color.FromArgb(255,222,161));
                g.DrawRectangle(edge,0,0,r.Width-1,r.Height-1);
                Color ink=Color.FromArgb(40,29,18);
                DrawLandingIcon(g,action,13,r.Height/2-11,ink);
                AtlasText(g,Text,new(45,0,r.Width-48,r.Height),15,ink);
            }else{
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
            }
            if(Focused && ShowFocusCues){
                using var focus=new Pen(primary?Color.FromArgb(62,41,20):AtlasPaper){DashStyle=DashStyle.Dot};
                g.DrawRectangle(focus,3,3,r.Width-7,r.Height-7);
            }
        }
    }

    static void DrawLandingIcon(Graphics g,LandingAction action,int x,int y,Color ink){
        var state=g.Save();
        g.TranslateTransform(x,y);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var stroke=new Pen(ink,1.6f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        switch(action){
            case LandingAction.Switch:
                g.DrawLine(stroke,2,7,19,7);
                g.DrawLines(stroke,new Point[]{new(15,3),new(19,7),new(15,11)});
                g.DrawLine(stroke,20,15,3,15);
                g.DrawLines(stroke,new Point[]{new(7,11),new(3,15),new(7,19)});
                break;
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
