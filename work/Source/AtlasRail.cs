// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    readonly AtlasAction[] railHeroes=new AtlasAction[4];
    readonly System.Windows.Forms.Timer railPulse=new(){Interval=1000};
    string railClock="";
    int RailTop=>Math.Clamp(ClientSize.Height/12,44,64);
    int RailPortraitHeight=>Math.Clamp(ClientSize.Height/10,58,86);
    int RailGroupHeight=>Math.Clamp(ClientSize.Height/24,22,34);
    int LinkStep=>Math.Clamp((ClientSize.Height-108-RailTop-RailPortraitHeight-2*RailGroupHeight)/9,28,47);
    int LinkTop(int i){
        int start=RailTop+RailPortraitHeight+12;
        return i switch{
            0=>start,
            7=>start+LinkStep+RailGroupHeight,
            1=>LinkTop(7)+LinkStep,
            9=>LinkTop(1)+LinkStep,
            2=>LinkTop(9)+LinkStep,
            8=>LinkTop(2)+LinkStep+RailGroupHeight,
            6=>LinkTop(8)+LinkStep,
            3=>LinkTop(4)-LinkStep,
            4=>LinkTop(5)-LinkStep,
            _=>ClientSize.Height-84
        };
    }

    void BuildRail(){
        for(int i=0;i<railHeroes.Length;i++){
            var button=railHeroes[i]=new AtlasAction{TabIndex=i};
            button.draw=(g,r,hot)=>PaintRailHero(g,r,button,hot);
            button.Click+=(_,_)=>{
                if(button.Tag is string hero){
                    if(hero!=ActiveCharacterName)ChooseCharacter(hero);
                    return;
                }
                bool more=CharacterNames.Length>3;
                if(!more && !CanChangeCharacter())return;
                landingPickerSlot=more?-1:CharacterNames.Length;
                SelectPage(OverviewPage);
                landingSlots[0].Focus();
            };
            Controls.Add(button);
        }
        int order=railHeroes.Length;
        foreach(int i in new[]{0,7,1,9,2,8,6,3,4,5})atlasMenu[i].TabIndex=order++;
        discord.TabIndex=order++;
        koFi.TabIndex=order;
        railPulse.Tick+=(_,_)=>RefreshRailClock();
        Disposed+=(_,_)=>railPulse.Dispose();
    }

    void LayoutRail(int inset){
        var saved=CharacterNames;
        var shown=saved.Take(3).ToArray();
        if(saved.Length>3 && !shown.Contains(ActiveCharacterName))shown[2]=ActiveCharacterName;
        int gap=RailWidth<190?4:6,width=RailWidth-inset*2;
        int add=shown.Length==0?width:RailWidth<190?27:33;
        for(int i=0;i<railHeroes.Length;i++){
            var button=railHeroes[i];
            if(i>shown.Length){button.Hide();continue;}
            string hero=i<shown.Length?shown[i]:null;
            bool more=saved.Length>3;
            button.Tag=hero;
            string label=hero==null?(more?"Show all characters":"Add character"):
                hero==ActiveCharacterName?hero+", active character":"Switch to "+hero;
            button.AccessibleName=label;
            dashTips.SetToolTip(button,label);
            if(hero==null)button.SetBounds(inset+width-add,RailTop,add,RailPortraitHeight);
            else{
                int left=(width-add)*i/shown.Length,right=(width-add)*(i+1)/shown.Length;
                button.SetBounds(inset+left,RailTop,right-left-gap,RailPortraitHeight);
            }
            button.Show();
            button.Invalidate();
        }
        railPulse.Enabled=page!=ShopOffersPage;
        if(railPulse.Enabled)RefreshRailClock();
    }

    void PaintRailHero(Graphics g,Rectangle r,AtlasAction button,bool hot){
        string hero=button.Tag as string;
        bool active=hero==ActiveCharacterName;
        g.Clear(AtlasRail);
        if(hero==null){
            DashBox(g,r,hot?LandingVersionFill:Color.FromArgb(43,41,37),hot?AtlasGold:LandingEdge,5);
            string label=r.Width>100?"+  Add character":CharacterNames.Length>3?"…":"+";
            DashText(g,label,r,r.Width>100?14:22,hot?AtlasGold:AtlasSoft,false,true);
            return;
        }
        if(r.Width>110){
            using var shade=new LinearGradientBrush(r,LandingPanel,Color.FromArgb(63,47,28),0f);
            g.FillRectangle(shade,r);
            int w=Math.Min(r.Height*4/5,r.Width/2);
            DrawHeroImage(g,new(0,0,w,r.Height),hero);
            AtlasText(g,hero,new(w+6,0,r.Width-w-8,r.Height-18),14,AtlasPaper);
            DashText(g,"Active",new(w+6,19,r.Width-w-8,r.Height-18),11,AtlasGold,true);
        }else{
            DrawHeroImage(g,r,hero);
            var bottom=new Rectangle(0,r.Bottom-31,r.Width,31);
            using var shade=new LinearGradientBrush(bottom,Color.Transparent,Color.FromArgb(242,14,13,12),90f);
            g.FillRectangle(shade,0,bottom.Top+1,r.Width,bottom.Height-1);
            AtlasText(g,hero,new(1,r.Bottom-20,r.Width-2,18),r.Width<46?10:r.Width<55?11:12,active?AtlasGold:AtlasPaper,true);
        }
        using var edge=new Pen(active||hot?AtlasGold:LandingEdge,hot?2:1){Alignment=PenAlignment.Inset};
        g.DrawRectangle(edge,0,0,r.Width-1,r.Height-1);
    }

    static string NextShopReset(PilotResult[] prices,int rank,long now){
        long next=long.MaxValue;
        foreach(var row in prices)
            if(row.Rank==rank && row.Until>now+5 && row.Until<next && TraderPilot.PublicVendors.Contains(row.Vendor))
                next=row.Until;
        return next==long.MaxValue?"":ShopOffersPanel.ShortClock(next-now);
    }
    void RefreshRailClock(){
        if(WindowState==FormWindowState.Minimized)return;
        string clock=!NeedsCharacter && pilot?.ReadState==CommunityReadState.Current?
            NextShopReset(pilot.Prices,atlasShopOffers?.Rank??1,pilot.Now.ToUnixTimeSeconds()):"";
        SetRailClock(clock);
    }
    void SetRailClock(string clock){
        if(clock==railClock)return;
        railClock=clock;
        atlasMenu[8].Invalidate();
    }
}
