// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Loot {
    const string CommunityInvite="https://discord.gg/RTkhmy8ZMt";
    const string KoFiUrl="https://ko-fi.com/wigbolt";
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
    static void AtlasText(Graphics g,string text,Rectangle rect,int px,Color ink,bool centered=false){
        using var font=new Font("Segoe UI",px,FontStyle.Bold,GraphicsUnit.Pixel);
        TextRenderer.DrawText(g,text,font,rect,ink,AtlasFlags|(centered?TextFormatFlags.HorizontalCenter:0));
    }
    // WinForms labels have no letter spacing. Measure the short captions at their actual pixel size.
    static void AtlasLabel(Graphics g,string text,Rectangle rect,int px,Color ink,float spacing){
        using var font=new Font("Segoe UI Semibold",px,GraphicsUnit.Pixel);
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
    static void AtlasMoney(Graphics g,long amount,Rectangle area,int px,bool right=false){
        long[] parts={amount/10000,amount/100%100,amount%100};
        int[] widths=new int[3];
        for(;;px--){
            using var font=new Font("Segoe UI Semibold",px,GraphicsUnit.Pixel);
            int coin=Math.Min(px,16),gap=Math.Min(12,px/2+3),width=-gap;
            for(int i=0;i<3;i++){
                if(parts[i]==0 && (i!=2 || amount!=0))continue;
                widths[i]=TextRenderer.MeasureText(g,parts[i].ToString(),font,Size.Empty,TextFormatFlags.NoPadding).Width;
                width+=coin+5+widths[i]+gap;
            }
            if(width>area.Width && px>11)continue;
            int x=right?area.Right-width:area.X;
            if(width>area.Width){
                AtlasText(g,FormatMoney(amount),area,px,AtlasPaper);
                return;
            }
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            for(int i=0;i<3;i++){
                if(widths[i]==0)continue;
                TextRenderer.DrawText(g,parts[i].ToString(),font,new Rectangle(x,area.Y,widths[i]+2,area.Height),AtlasPaper,AtlasFlags);
                x+=widths[i]+5;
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
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(AtlasWordmark.Value,new Rectangle(inset,y+(44-h)/2,w,h));
        g.Restore(state);
    }
    static void AtlasTitle(Graphics g,string text,Rectangle rect,int px){
        using var font=new Font("Palatino Linotype",px,FontStyle.Bold,GraphicsUnit.Pixel);
        TextRenderer.DrawText(g,text,font,rect,AtlasPaper,TextFormatFlags.NoPadding|
            TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
    }
    sealed class AtlasAction:Button {
        public Action<Graphics,Rectangle,bool> draw;
        public AtlasAction(){DoubleBuffered=true;FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            draw(e.Graphics,ClientRectangle,(Focused && ShowFocusCues) || ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }
    }
    readonly AtlasAction[] atlasMenu=new AtlasAction[7],regions=new AtlasAction[3];
    AtlasAction discord,koFi;
    int region=-1;
    void BuildAtlas(){
        AtlasAction Add(string text,Action click,Action<Graphics,Rectangle,bool> paint){
            var b=new AtlasAction{Text=text,AccessibleName=text,draw=paint};
            b.Click+=delegate{click();};
            Controls.Add(b);
            return b;
        }
        void Link(int i,string glyph,string label,Action click){
            atlasMenu[i]=Add(label,click,(g,r,hot)=>{
                bool selected=(i==6?3:i<3?i:-1)==page;
                g.Clear(hot?Color.FromArgb(52,46,36):AtlasRail);
                if(selected){
                    using var active=new LinearGradientBrush(r,Color.FromArgb(61,49,32),Color.FromArgb(34,32,27),0f);
                    g.FillRectangle(active,r);
                }
                if(selected){using var bar=new SolidBrush(AtlasGold);g.FillRectangle(bar,0,0,2,r.Height);}
                var ink=!atlasMenu[i].Enabled?Color.Gray:selected?Color.FromArgb(255,209,140):i==5 || hot?AtlasGold:Color.FromArgb(227,223,214);
                using var font=new Font("Segoe MDL2 Assets",17,GraphicsUnit.Pixel);
                TextRenderer.DrawText(g,glyph,font,new Rectangle(9,0,32,r.Height),selected || hot || i==5?ink:AtlasSoft,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                int left=r.Width<172?37:48;
                AtlasText(g,atlasMenu[i].Text,new(left,0,r.Width-left,r.Height),r.Width<172?12:i==5?14:15,ink);
            });
        }
        Link(0,"\uE80A","Overview",()=>{region=-1;SelectPage(0);});
        Link(1,"\uE916","Session",()=>SelectPage(1));
        Link(2,"\uE8F1","Recipe book",()=>SelectPage(2));
        Link(6,"\uE719","Trading Post",()=>SelectPage(3));
        Link(3,"\uE7F4","Overlay",OverlayMenu);
        Link(4,"\uE713","Settings",ShowSettings);
        Link(5,"\uE72C","Check for updates",()=>{if(available==null)CheckUpdates();ShowUpdates();});
        for(int i=0;i<3;i++){
            int map=i;
            regions[i]=Add(Regions[i],()=>{region=region==map?-1:map;raidOffset=0;LayoutHome();},
                (g,r,hot)=>DrawRegion(g,r,map,hot));
            dashTips.SetToolTip(regions[i],"Filter recent expeditions by "+Regions[i]+" · Click again to clear");
        }
        void OpenLink(string url,string title){
            try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}
            catch(Exception e)when(e is System.ComponentModel.Win32Exception or InvalidOperationException){
                MessageBox.Show(this,"Open this link in your browser:\n"+url,title);
            }
        }
        discord=Add("Join Discord",()=>OpenLink(CommunityInvite,"Join Discord"),DrawDiscord);
        dashTips.SetToolTip(discord,"Join HUNGER Buddy on Discord · "+CommunityInvite);
        koFi=Add("Support development on Ko-fi",()=>OpenLink(KoFiUrl,"Ko-fi"),(g,r,hot)=>{
            g.Clear(hot?Color.FromArgb(52,46,36):AtlasInk);
            DashText(g,"♥",new(0,0,24,r.Height),17,AtlasGold,false,true);
            DashText(g,r.Width<140?"Ko-fi":"Support on Ko-fi",new(26,0,r.Width-26,r.Height),14,hot?AtlasPaper:AtlasGold,true);
        });
        dashTips.SetToolTip(koFi,"Support development on Ko-fi · "+KoFiUrl);
    }
    void AtlasVisible(bool visible){
        foreach(var b in atlasMenu)b.Visible=visible;
        foreach(var b in regions)b.Visible=visible && page==0;
        discord.Visible=visible && page==0;
        koFi.Visible=visible;
        if(!visible){atlasTrade?.Hide();raidScroll.Hide();LayoutAtlasBook(Rectangle.Empty,-1);}
    }
    void AtlasUpdate(){
        if(atlasMenu[5]!=null)atlasMenu[5].Text=available!=null?"Update available":checking?"Checking…":"Check for updates";
    }
    static void DrawDiscord(Graphics g,Rectangle r,bool hot){
        g.Clear(AtlasInk);
        DashBox(g,r,hot?Color.FromArgb(67,69,101):Color.FromArgb(49,49,56),hot?Color.FromArgb(141,150,255):Color.FromArgb(83,83,94));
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
        var state=g.Save();g.TranslateTransform(14,10);
        g.FillPath(Brushes.White,shape);g.Restore(state);
        DashText(g,"Join Discord",new(51,0,99,r.Height),15,Paper,true);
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
    int RailWidth=>Math.Clamp(ClientSize.Width*227/1200,179,232);
    int AtlasMargin=>Math.Max(ClientSize.Width<1060?20:32,MarginX);
    int AtlasLeft=>RailWidth+AtlasMargin;
    int AtlasWidth=>ClientSize.Width-AtlasLeft-AtlasMargin;
    int ArtHeight=>Math.Clamp(ClientSize.Height-579,108,181);
    int RecentTop=>ArtHeight+208;
    Rectangle AtlasMetric(int i)=>new(AtlasLeft+(AtlasWidth+14)*i/4,88,(AtlasWidth+14)*(i+1)/4-(AtlasWidth+14)*i/4-(i==3?14:0),88);
    int LinkStep=>Math.Clamp((ClientSize.Height-208)/10,36,48);
    int LinkTop(int i){
        int shift=Math.Clamp((ClientSize.Height-572)/6,0,31);
        if(i==6)return LinkTop(2)+LinkStep;
        return i<2?104+shift+i*LinkStep:i==2?151+shift+i*LinkStep:
            ClientSize.Height-30-shift/2-(6-i)*LinkStep-(i==5?0:shift/2);
    }
    void LayoutAtlas(){
        AtlasVisible(true);
        AtlasUpdate();
        int right=AtlasLeft+AtlasWidth,h=ClientSize.Height;
        int inset=RailWidth<205?9:16;
        for(int i=0;i<atlasMenu.Length;i++)atlasMenu[i].SetBounds(inset,LinkTop(i),RailWidth-2*inset,LinkStep-3);
        foreach(var b in atlasMenu)b.Invalidate();
        helpButton.SetBounds(right-65,h-39,65,30);
        int supportWidth=AtlasWidth<720?72:150;
        koFi.SetBounds(helpButton.Left-supportWidth-12,h-39,supportWidth,30);
        shortcuts.SetBounds(AtlasLeft,h-39,176,30);
        LayoutAtlasBook(new Rectangle(AtlasLeft,0,AtlasWidth,h-46),page);
        LayoutTrading(new Rectangle(RailWidth,0,ClientSize.Width-RailWidth,h-46));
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
        discord.SetBounds(right-158,26,158,40);
        endRaid.SetBounds(right-283,28,110,36);
        int tableTop=page==1?220:RecentTop;
        filterButton.SetBounds(AtlasLeft+TableWidth-126,tableTop+10,126,32);
        filterButton.Visible=page<=1 && Runs.Count>0;
        filterButton.Text=filters[filter]+"   ▾";
        bestLink.Visible=page<=1 && CurrentStats.best!=null;
        bestLink.Bounds=AtlasMetric(3);
        bestLink.Invalidate();
        if(CurrentStats.best!=null)dashTips.SetToolTip(bestLink,FormatMoney(CurrentStats.best.value)+" • Open report");
        LayoutRaidList(tableTop+60);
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
            string rate=stats.count==0?"—":(100.0*stats.wins/stats.count).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";
            AtlasText(g,rate,new(x,r.Y+34,w,41),30,AtlasPaper);
            string count=$"{stats.wins} of {stats.count} raids";
            bool inline=w>=200 && count.Length<=14 && rate.Length<=5;
            DashText(g,count,inline?new(x+95,r.Y+47,w-95,24):new(x,r.Y+68,w,18),13,AtlasSoft);
            return;
        }
        long? amount=i switch{
            1=>stats.total,
            2=>stats.count>0?(long)Math.Round((decimal)stats.total/stats.count):null,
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
        if(page==2)CompendiumSurface(g,new(RailWidth,0,ClientSize.Width-RailWidth,h-46),false);
        g.FillRectangle(rail,0,0,RailWidth,h);
        AtlasBrand(g,RailWidth,Math.Clamp(LinkTop(0)-105,13,29));
        AtlasLabel(g,"EXPEDITIONS",new(31,LinkTop(0)-28,145,22),11,Color.FromArgb(175,167,149),2);
        AtlasLabel(g,"TOOLS",new(31,LinkTop(2)-28,145,22),11,Color.FromArgb(175,167,149),2);
        g.DrawLine(line,16,LinkTop(5)-8,RailWidth-16,LinkTop(5)-8);
        g.DrawLine(line,x,h-46,x+w,h-46);
        DashText(g,"v"+Application.ProductVersion,new(RailWidth<205?46:64,LinkTop(5)+LinkStep-6,RailWidth-67,19),12,Color.FromArgb(153,153,148));
        if(page>=2)return;
        if(page!=0){DrawStatistics(g,x,w,h);return;}
        AtlasTitle(g,"Expedition atlas",new(x,15,w-291,60),w<725?30:37);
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
