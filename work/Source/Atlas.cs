// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Loot {
    const string CommunityInvite="https://discord.gg/RTkhmy8ZMt";
    const string KoFiUrl="https://ko-fi.com/wigbolt";
    static readonly Color ProfitInk=Color.FromArgb(28,236,33);
    static readonly Color AtlasInk=Color.FromArgb(36,36,34),AtlasRail=Color.FromArgb(27,27,25),
        AtlasGold=Color.FromArgb(240,180,97),AtlasRule=Color.FromArgb(59,58,54);
    static readonly string[] Regions={Farm,Bridge,Forest};
    static readonly Lazy<Bitmap> Landscapes=new(()=>{
        using var stream=Resource("maps");
        using var source=Image.FromStream(stream);
        return new Bitmap(source);
    });
    static readonly Color AtlasPaper=Color.FromArgb(255,248,233),AtlasSoft=Color.FromArgb(198,193,182);
    static void Landscape(Graphics g,int index,Rectangle area){
        var art=Landscapes.Value;
        int height=art.Height/3;
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        int w=Math.Min(art.Width,(height-2)*area.Width/area.Height);
        int h=Math.Min(height-2,art.Width*area.Height/area.Width);
        g.DrawImage(art,area,new Rectangle((art.Width-w)/2,index*height+(height-h)/2,w,h),GraphicsUnit.Pixel);
        g.Restore(state);
    }
    const TextFormatFlags AtlasFlags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
        TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
    // Measure with the same GDI surface and font as the final draw, including localized labels.
    static int FitCaption(Graphics g,string text,int width,int px,UiFont.Weight weight=UiFont.Weight.Bold){
        if(px<=11 || width<=0)return px;
        using var font=PanelFont(g,px,weight);
        int measured=TextRenderer.MeasureText(g,text,font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
        return measured<=width?px:Math.Max(11,px*width/measured);
    }
    static void AtlasText(Graphics g,string text,Rectangle rect,int px,Color ink,bool centered=false){
        using var font=PanelFont(g,px,UiFont.Weight.Bold);
        TextRenderer.DrawText(g,text,font,rect,ink,AtlasFlags|(centered?TextFormatFlags.HorizontalCenter:0));
    }
    // WinForms labels have no letter spacing. Measure the short captions at their actual pixel size.
    static void AtlasLabel(Graphics g,string text,Rectangle rect,int px,Color ink,float spacing){
        using var font=PanelFont(g,px,UiFont.Weight.Semibold);
        var widths=new int[text.Length];
        int total=0;
        for(int i=0;i<text.Length;i++){
            widths[i]=TextRenderer.MeasureText(g,text[i].ToString(),font,Size.Empty,TextFormatFlags.NoPadding).Width;
            total+=widths[i];
        }
        spacing=Math.Min(spacing,(rect.Width-total)/(float)Math.Max(1,text.Length-1));
        float x=rect.X;
        for(int i=0;i<text.Length;i++){
            TextRenderer.DrawText(g,text[i].ToString(),font,new Rectangle((int)Math.Round(x),rect.Y,widths[i]+3,rect.Height),ink,AtlasFlags);
            x+=widths[i]+spacing;
        }
    }
    static void AtlasMoney(Graphics g,long amount,Rectangle area,int px,bool right=false,Color? tint=null,bool bold=false,bool compact=false,bool gain=false){
        long[] parts={amount/10000,amount/100%100,amount%100};
        int[] widths=new int[3];
        int first=amount>=10000?0:amount>=100?1:2;
        string Part(int i)=>(gain && amount>0 && i==first?"+ ":"")+parts[i];
        for(;;px--){
            using var font=PanelFont(g,px,bold?UiFont.Weight.Bold:UiFont.Weight.Semibold);
            bool tight=tint.HasValue && area.Width<135;
            int coin=Math.Min(px,tight?11:bold?19:16),gap=tight?4:Math.Min(12,px/2+3),width=-gap,pad=tight?2:5;
            if(compact){coin=Math.Max(10,px*9/10);gap=Math.Max(3,px/4);width=-gap;pad=2;}
            for(int i=0;i<3;i++){
                if(parts[i]==0 && (i!=2 || amount!=0))continue;
                widths[i]=TextRenderer.MeasureText(g,Part(i),font,Size.Empty,TextFormatFlags.NoPadding).Width;
                width+=coin+pad+widths[i]+gap;
            }
            if(width>area.Width && px>11)continue;
            int x=right?area.Right-width:area.X;
            if(width>area.Width){
                AtlasText(g,FormatMoney(amount),area,px,tint??AtlasPaper);
                return;
            }
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            for(int i=0;i<3;i++){
                if(widths[i]==0)continue;
                var bounds=new Rectangle(x,area.Y,widths[i]+2,area.Height);
                string digits=Part(i);
                if(gain){
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
                        if(dx==0 && dy==0)continue;
                        var edge=bounds;
                        edge.Offset(dx,dy);
                        TextRenderer.DrawText(g,digits,font,edge,Color.Black,AtlasFlags);
                    }
                }
                TextRenderer.DrawText(g,digits,font,bounds,tint??AtlasPaper,AtlasFlags);
                x+=widths[i]+pad;
                Coin(g,i,x,area.Y+(area.Height-coin)/2,coin);
                x+=coin+gap;
            }
            return;
        }
    }
    static readonly Lazy<Bitmap> AtlasWordmark=new(()=>{
        using var stream=Resource("wordmark");
        using var image=Image.FromStream(stream);
        return new Bitmap(image);
    });
    static void AtlasBrand(Graphics g,int width,int y){
        int inset=width<205?15:21;
        int w=width-2*inset,h=(int)Math.Round(w*200.0/960);
        DrawWordmark(g,new(inset,y+(44-h)/2,w,h));
    }
    static void DrawWordmark(Graphics g,Rectangle bounds){
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(AtlasWordmark.Value,bounds);
        g.Restore(state);
    }
    // Draw after panel content in device pixels, including the scaled F6 canvas.
    static void OverlayFrame(Graphics g,Rectangle bounds,int footerHeight=40){
        int w=bounds.Width,h=bounds.Height;
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.None;
        using var edge=new Pen(Color.FromArgb(103,91,73));
        using var inset=new Pen(AtlasRule);
        using var tip=new Pen(Color.FromArgb(189,144,82));
        g.DrawRectangle(Pens.Black,0,0,w-1,h-1);
        g.DrawRectangle(edge,1,1,w-3,h-3);
        g.DrawRectangle(inset,4,4,w-9,h-9);
        int length=Math.Clamp(w/70,12,24);
        foreach(int x in new[]{4,w-5})foreach(int y in new[]{4,h-5}){
            g.DrawLine(tip,x,y,x+(x==4?length:-length),y);
            g.DrawLine(tip,x,y,x,y+(y==4?length:-length));
        }
        int width=Math.Clamp(w/12,98,124),height=width*200/960;
        int cx=w/2,cy=h-footerHeight/2;
        DrawWordmark(g,new(cx-width/2,cy-height/2,width,height));
        int gap=width/2+12;
        g.DrawLine(edge,cx-gap-32,cy,cx-gap,cy);
        g.DrawLine(edge,cx+gap,cy,cx+gap+32,cy);
        g.Restore(state);
    }
    static void AtlasTitle(Graphics g,string text,Rectangle rect,int px){
        using var font=PanelFont(g,px,UiFont.Weight.Bold);
        TextRenderer.DrawText(g,text,font,rect,AtlasPaper,TextFormatFlags.NoPadding|
            TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
    }
    sealed class AtlasAction:Button {
        public Action<Graphics,Rectangle,bool> draw;
        public AtlasAction(){DoubleBuffered=true;FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            draw(e.Graphics,ClientRectangle,Enabled && ((Focused && ShowFocusCues) || ClientRectangle.Contains(PointToClient(Cursor.Position))));
        }
    }
    readonly AtlasAction[] atlasMenu=new AtlasAction[10],regions=new AtlasAction[3];
    const string KoFiLabel="Buy me a coffee";
    AtlasAction discord,koFi;
    int region=-1;
    bool AtlasLinkSelected(int i)=>i switch{
        0=>page==OverviewPage,
        1=>page is 0 or 1,
        2=>page==2,
        6=>page==3,
        7=>page==4,
        8=>page==ShopOffersPage,
        9=>page==QuestPage,
        _=>false
    };
    void BuildAtlas(){
        AtlasAction Add(string text,Action click,Action<Graphics,Rectangle,bool> paint){
            var b=new AtlasAction{Text=text,AccessibleName=text,draw=paint};
            b.Click+=delegate{click();};
            Controls.Add(b);
            return b;
        }
        void Link(int i,string glyph,string label,Action click){
            atlasMenu[i]=Add(label,click,(g,r,hot)=>{
                bool selected=AtlasLinkSelected(i);
                g.Clear(hot?Color.FromArgb(52,46,36):AtlasRail);
                if(selected){
                    using var active=new LinearGradientBrush(r,Color.FromArgb(61,49,32),Color.FromArgb(34,32,27),0f);
                    g.FillRectangle(active,r);
                }
                if(selected){using var bar=new SolidBrush(AtlasGold);g.FillRectangle(bar,0,0,2,r.Height);}
                var ink=!atlasMenu[i].Enabled?Color.Gray:selected?Color.FromArgb(255,209,140):i==5 || hot?AtlasGold:Color.FromArgb(227,223,214);
                if(i==5){
                    DashText(g,atlasMenu[i].Text,new(0,0,r.Width,r.Height),r.Width<100?10:11,ink,true,false,true);
                    return;
                }
                using var font=new Font("Segoe MDL2 Assets",17*PanelTextScale(g),GraphicsUnit.Pixel);
                TextRenderer.DrawText(g,glyph,font,new Rectangle(4,0,28,r.Height),selected || hot || i==5?ink:AtlasSoft,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                int left=r.Width<172?34:39;
                string status=i==8?railClock:i==3?(overlayEnabled?"On":"Off"):"";
                if(status.Length>0)DashText(g,status,new(r.Width-56,0,54,r.Height),11,
                    i==3?(overlayEnabled?Color.FromArgb(176,207,160):AtlasSoft):AtlasGold,false,false,true);
                int available=r.Width-left-(status.Length>0?58:0);
                string title=atlasMenu[i].Text;
                AtlasText(g,title,new(left,0,available,r.Height),FitCaption(g,title,available,r.Width<172?12:14),ink);
            });
        }
        Link(0,"\uE80A","Overview",()=>SelectPage(OverviewPage));
        Link(1,"\uE826","Expeditions",()=>NavigateAtlas(0));
        Link(9,"\uE8FD","Quests",()=>{SelectPage(QuestPage);atlasQuests?.CheckCatalog();});
        Link(2,"\uE8F1","Crafting",()=>{SelectPage(2);atlasBook.OpenAssistant();});
        Link(6,"\uE719","Trading Post",()=>SelectPage(3));
        Link(8,"\uE7BF","Shop offers",()=>SelectPage(ShopOffersPage));
        Link(7,"\uE7B8","My Stash",()=>SelectPage(4));
        Link(3,"\uE7F4","Overlay",OverlayMenu);
        Link(4,"\uE713","Settings",ShowSettings);
        Link(5,"\uE72C","Check for updates",()=>{if(available==null)CheckUpdates();ShowUpdates();});
        for(int i=0;i<3;i++){
            int map=i;
            regions[i]=Add(Regions[i],()=>{region=region==map?-1:map;raidOffset=0;LayoutHome();},
                (g,r,hot)=>DrawRegion(g,r,map,hot));
            dashTips.SetToolTip(regions[i],"Filter recent expeditions by "+Regions[i]+" · Click again to clear");
        }
        discord=Add("Join Discord",()=>OpenLink(CommunityInvite,"Join Discord"),DrawDiscord);
        dashTips.SetToolTip(discord,"Join HUNGER Buddy on Discord · "+CommunityInvite);
        koFi=Add(KoFiLabel,()=>OpenLink(KoFiUrl,KoFiLabel),(g,r,hot)=>{
            g.Clear(AtlasRail);
            DashBox(g,r,hot?Color.FromArgb(74,54,30):Color.FromArgb(51,43,33),LandingEdge,5);
            var ink=Color.FromArgb(255,208,140);
            int y=r.Height/2;
            using var pen=new Pen(ink,1.3f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawArc(pen,20,y-5,6,8,-90,180);
            g.DrawRectangle(pen,10,y-5,13,10);
            DashText(g,"♥",new(10,0,13,r.Height),9,ink,false,true);
            DashText(g,"Ko-fi",new(32,0,r.Width-32,r.Height),13,ink,true);
        });
        BuildRail();
        dashTips.SetToolTip(atlasMenu[8],"Next confirmed shop reset at the selected reputation");
        dashTips.SetToolTip(koFi,KoFiLabel+" · "+KoFiUrl);
    }
    void OpenLink(string url,string title){
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}
        catch(Exception e)when(e is System.ComponentModel.Win32Exception or InvalidOperationException){
            MessageBox.Show(this,"Open this link in your browser:\n"+url,title);
        }
    }
    void AtlasVisible(bool visible){
        for(int i=0;i<atlasMenu.Length;i++){
            atlasMenu[i].Visible=visible;
            atlasMenu[i].Enabled=i==0 || !NeedsCharacter;
        }
        foreach(var b in regions)b.Visible=visible && page==0;
        shortcuts.Visible=visible && !NeedsCharacter;
        koFi.Visible=discord.Visible=visible;
        if(!visible){
            railPulse.Stop();
            foreach(var button in railHeroes)button.Hide();
            sessionNav.Hide();
            LayoutLanding(false);
            DismissDetail();
            atlasStorage?.Hide();
            atlasTrade?.Hide();
            atlasShopOffers?.Hide();
            atlasQuests?.Hide();
            raidScroll.Hide();
            LayoutAtlasBook(Rectangle.Empty,-1);
        }
    }
    void AtlasUpdate(){
        if(atlasMenu[5]!=null)atlasMenu[5].Text=available!=null?"Update available":checking?"Checking…":"Check for updates";
    }
    void DrawDiscord(Graphics g,Rectangle r,bool hot){
        g.Clear(AtlasRail);
        DashBox(g,r,hot?Color.FromArgb(57,59,82):Color.FromArgb(41,42,55),Color.FromArgb(67,69,87),5);
        var ink=Color.FromArgb(202,207,251);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var shape=new GraphicsPath();
        shape.AddBezier(0,16,0,11,1,6,4,2);
        shape.AddLine(4,2,10,0);shape.AddLine(10,0,11,2);shape.AddLine(11,2,16,2);
        shape.AddLine(16,2,17,0);shape.AddLine(17,0,23,2);
        shape.AddBezier(23,2,26,6,27,11,27,16);
        shape.AddLine(27,16,21,20);shape.AddLine(21,20,19,17);
        shape.AddBezier(19,17,26,14,14,19,5,14);
        shape.AddLine(5,14,8,17);shape.AddLine(8,17,6,20);shape.CloseFigure();
        shape.AddEllipse(7,8,4,5);shape.AddEllipse(16,8,4,5);
        var state=g.Save();
        g.TranslateTransform(4,r.Height/2-6);g.ScaleTransform(.62f,.62f);
        using var brush=new SolidBrush(ink);
        g.FillPath(brush,shape);g.Restore(state);
        DashText(g,"Discord",new(25,0,r.Width-25,r.Height),12,ink,true);
    }
    void DrawRegion(Graphics g,Rectangle r,int i,bool hot){
        Landscape(g,i,r);
        using var dark=new LinearGradientBrush(r,Color.Transparent,Color.Black,90f);
        dark.InterpolationColors=new ColorBlend{
            Positions=new[]{0f,.16f,.61f,1f},
            Colors=new[]{Color.FromArgb(0,18,18,15),Color.FromArgb(0,18,18,15),Color.FromArgb(163,18,18,15),Color.FromArgb(250,11,11,9)}
        };
        g.FillRectangle(dark,r);
        var group=allStats.maps.Find(a=>a.name==Regions[i]);
        int y=r.Height-98,pad=r.Width<225?12:18;
        AtlasLabel(g,$"{group?.wins??0} / {group?.count??0} EXTRACTED",new(pad,y,r.Width-2*pad,20),11,Color.FromArgb(255,218,153),1.6f);
        AtlasTitle(g,Regions[i],new(pad,y+18,r.Width-pad-4,34),r.Width<225?20:25);
        AtlasMoney(g,group?.total??0,new(pad,y+55,r.Width-pad-8,28),17);
        using var border=new Pen(hot || region==i?AtlasGold:Color.FromArgb(60,255,234,184),region==i?4:1);
        g.DrawRectangle(border,0,0,r.Width-1,r.Height-1);
    }
    int RailWidth=>Math.Clamp(ClientSize.Width*227/1200,179,200);
    int AtlasMargin=>Math.Max(ClientSize.Width<1060?20:32,MarginX);
    int AtlasLeft=>RailWidth+AtlasMargin;
    int AtlasWidth=>ClientSize.Width-AtlasLeft-AtlasMargin;
    int ArtHeight=>Math.Clamp(ClientSize.Height-579,108,181);
    int RecentTop=>ArtHeight+208;
    Rectangle AtlasMetric(int i)=>new(AtlasLeft+(AtlasWidth+14)*i/4,88,(AtlasWidth+14)*(i+1)/4-(AtlasWidth+14)*i/4-(i==3?14:0),88);
    void LayoutAtlas(){
        if(atlasDetail!=null && page!=atlasDetail.SourcePage)DismissDetail();
        AtlasVisible(true);
        AtlasUpdate();
        int right=AtlasLeft+AtlasWidth,h=ClientSize.Height;
        int inset=RailWidth<190?9:12;
        for(int i=0;i<atlasMenu.Length;i++)atlasMenu[i].SetBounds(inset,LinkTop(i),RailWidth-2*inset,LinkStep-3);
        foreach(var b in atlasMenu)b.Invalidate();
        helpButton.SetBounds(right-65,h-39,65,30);
        LayoutRail(inset);
        int split=RailWidth/2+3;
        discord.SetBounds(inset,h-43,split-inset,33);
        koFi.SetBounds(split+5,h-43,RailWidth-inset-split-5,33);
        atlasMenu[5].SetBounds(inset+70,h-84,RailWidth-2*inset-70,31);
        shortcuts.SetBounds(AtlasLeft,h-39,176,30);
        LayoutAtlasBook(new Rectangle(AtlasLeft,0,AtlasWidth,h-46),page);
        LayoutTrading(new Rectangle(RailWidth,0,ClientSize.Width-RailWidth,h-46));
        LayoutQuests(new Rectangle(RailWidth,0,ClientSize.Width-RailWidth,h-46));
        LayoutShopOffers(new Rectangle(RailWidth,0,ClientSize.Width-RailWidth,h-46));
        sessionNav.Visible=page<=1 && atlasDetail==null;
        sessionNav.Text=page==1?"‹  Back to expeditions":"View session";
        sessionNav.SetBounds(page==1?AtlasLeft:right-282,page==1?7:28,page==1?170:112,page==1?28:36);
        shareRecap.Visible=page==1 && session.Count>0;
        older.Visible=newer.Visible=page==1 && journal.Count>session.Count;
        older.Enabled=sessionOffset+session.Count<journal.Count;
        newer.Enabled=sessionOffset>0;
        shareRecap.SetBounds(right-142,24,142,36);
        older.SetBounds(right-309,24,75,36);
        newer.SetBounds(right-228,24,78,36);
        shareRecap.BackColor=Gold;
        for(int i=0;i<3;i++){
            int pitch=(AtlasWidth+15)/3;
            regions[i].SetBounds(AtlasLeft+i*pitch,195,pitch-15,ArtHeight);
            regions[i].Invalidate();
        }
        endRaid.SetBounds(right-110,28,110,36);
        int tableTop=page==1?220:RecentTop;
        filterButton.SetBounds(AtlasLeft+TableWidth-126,tableTop+10,126,32);
        filterButton.Visible=page<=1 && Runs.Count>0;
        filterButton.Text=filters[filter]+"   ▾";
        bestLink.Visible=page<=1 && CurrentStats.best!=null;
        bestLink.Bounds=AtlasMetric(3);
        bestLink.Invalidate();
        if(CurrentStats.best!=null)dashTips.SetToolTip(bestLink,FormatMoney(CurrentStats.best.value)+" • Open report");
        if(atlasDetail==null)LayoutRaidList(tableTop+60);
        else {
            foreach(var b in reports)b.Hide();
            foreach(var b in regions)b.Hide();
            bestLink.Visible=filterButton.Visible=raidScroll.Visible=shareRecap.Visible=older.Visible=newer.Visible=false;
            atlasDetail.SetBounds(AtlasLeft,0,AtlasWidth,h-46);
            atlasDetail.BringToFront();
        }
        UpdateOverview();
        LayoutLanding(page==OverviewPage);
    }
    int atlasRows;
    void AtlasStat(Graphics g,Rectangle r,int i){
        var stats=CurrentStats;
        int pad=i==0?0:Math.Min(22,r.Width/10),w=r.Width-pad-4;
        int x=r.X+pad;
        string label=i switch{0=>"Extraction rate",1=>"Extracted loot",2=>"Average per raid",_=>"Best extraction"};
        using var rule=new Pen(AtlasRule);
        if(i>0)g.DrawLine(rule,r.Left,r.Top+12,r.Left,r.Bottom-12);
        AtlasLabel(g,label.ToUpperInvariant(),new(x,r.Y+13,w,22),w<162?11:12,Color.FromArgb(218,189,145),1.55f);
        if(i==0){
            string rate=Percent(stats.wins,stats.count,precise:true);
            AtlasText(g,rate,new(x,r.Y+34,w,41),30,AtlasPaper);
            string count=$"{stats.wins} of {stats.count} raids";
            DashText(g,count,new(x,r.Y+68,w,18),13,AtlasSoft);
            return;
        }
        long? amount=i switch{
            1=>stats.total,
            2=>stats.count>0?ReportCalculations.DashboardAverage(stats.total,stats.count):null,
            _=>stats.best?.value
        };
        if(amount.HasValue)AtlasMoney(g,amount.Value,new(x,r.Y+34,w,41),30);
        else DashText(g,"—",new(x,r.Y+30,w,35),22,Paper);
        if(i==3?stats.best?.partial==true:stats.partial>0)
            DashText(g,"Estimated",new(x,r.Y+69,w,17),12,AtlasGold);
    }
    void DrawAtlas(Graphics g){
        g.Clear(AtlasInk);
        int x=AtlasLeft,w=AtlasWidth,h=ClientSize.Height;
        using var rail=new SolidBrush(AtlasRail);
        using var line=new Pen(AtlasRule);
        g.FillRectangle(rail,0,0,RailWidth,h);
        AtlasBrand(g,RailWidth,(RailTop-44)/2);
        foreach(var (id,name) in new[]{(7,"CHARACTER"),(8,"TRADERS")})
            AtlasLabel(g,name,new(23,LinkTop(id)-RailGroupHeight,RailWidth-32,RailGroupHeight),10,AtlasSoft,1.8f);
        g.DrawLine(line,12,LinkTop(3)-7,RailWidth-12,LinkTop(3)-7);
        g.DrawLine(line,12,h-49,RailWidth-12,h-49);
        g.DrawLine(line,x,h-46,x+w,h-46);
        DashText(g,"v"+Application.ProductVersion,new(8,h-84,71,31),10,AtlasSoft);
        if(page==OverviewPage){DrawLanding(g);return;}
        if(page>=2||atlasDetail!=null)return;
        if(page==1){DrawStatistics(g,x,w,h);return;}
        AtlasTitle(g,"Expedition atlas",new(x,15,w-294,60),w<725?30:37);
        for(int i=0;i<4;i++)AtlasStat(g,AtlasMetric(i),i);
        foreach(int y in new[]{87,176})g.DrawLine(line,x,y,x+w,y);
        AtlasTitle(g,region<0?"Recent expeditions":Regions[region]+"  ·  Recent expeditions",new(x,RecentTop+5,w-(LastRaidOffset>0?246:135),37),w<740?19:25);
        if(atlasRows==0)DashText(g,journalError?"Could not read local history.":journal.Count==0?
            "Your first report will appear here.":"No raids match this filter.",new(x,RecentTop+50,w,45),16,DashMuted,false,true);
    }
    static void AtlasRow(Graphics g,Rectangle r,Expedition run,bool hot){
        int w=r.Width,h=r.Height,cy=h/2;
        g.Clear(hot?Color.FromArgb(49,48,44):AtlasInk);
        using var line=new Pen(AtlasRule);
        g.DrawLine(line,0,0,w,0);
        if(RunDate(run,out var dt)){
            DashText(g,dt.ToString("HH:mm"),new(0,cy-19,54,20),14,AtlasSoft);
            DashText(g,dt.ToString("dd MMM",System.Globalization.CultureInfo.InvariantCulture),new(0,cy+1,60,17),12,DashMuted);
        }else DashText(g,"?",new(0,0,47,h),14,DashMuted);
        int i=Array.IndexOf(Regions,run.map);
        if(i>=0)Landscape(g,i,new Rectangle(65,cy-19,65,39));
        int pill=w-(w<700?331:w<840?380:431);
        bool stack=pill<410;
        AtlasText(g,i<0?"Unknown map":run.map,new(stack?138:152,stack?cy-21:0,pill-(stack?140:250),stack?22:h),w<670?14:16,Color.FromArgb(243,238,227));
        DashText(g,run.party is >=1 and <=3?PartyLabel(run.party):"Party unknown",new(stack?138:pill-92,stack?cy:0,100,stack?20:h),14,DashMuted);
        bool won=run.result=="Extracted";
        var ink=won?Color.FromArgb(165,214,179):Color.FromArgb(237,171,153);
        var badge=new Rectangle(pill,cy-14,110,28);
        DashBox(g,badge,won?Color.FromArgb(47,55,49):Color.FromArgb(59,47,44),won?Color.FromArgb(66,81,69):Color.FromArgb(83,65,57));
        int mark=pill+(won?17:32);
        using var stroke=new Pen(ink,1.8f);
        using var statusInk=new SolidBrush(ink);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(won){
            g.DrawLine(stroke,mark,cy+4,mark+9,cy-5);
            g.DrawLines(stroke,new Point[]{new(mark+2,cy-5),new(mark+9,cy-5),new(mark+9,cy+2)});
        }else{
            g.FillEllipse(statusInk,mark,cy-6,11,10);
            g.FillRectangle(statusInk,mark+3,cy+2,5,4);
            for(int j=2;j<=6;j+=4)g.FillEllipse(Brushes.Black,mark+j,cy-2,3,3);
        }
        AtlasText(g,run.result,new(mark+18,0,74,h),14,ink);
        DashText(g,run.Duration,new(pill+(w>=840?136:111),0,65,h),14,DashMuted,false,true);
        int moneyX=pill+(w>=840?204:177);
        AtlasMoney(g,run.value,new(moneyX,run.partial?cy-19:cy-12,w-moneyX-28,24),17,true);
        if(run.partial)DashText(g,"Estimated",new(w-150,cy+3,124,18),12,AtlasGold,false,false,true);
        DashText(g,"›",new(w-18,0,18,h),19,AtlasGold,false,true);
    }
}
