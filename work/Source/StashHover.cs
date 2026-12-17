// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    Bitmap stashTabs,stashTile;
    Entry stashItem;
    Point stashPause;
    long stashSince,lastStashRead;
    static readonly Rectangle StashGrid=new(67,275,1114,1002);
    static Rectangle StorageArea(bool tall)=>tall?new Rectangle(67,275,1114,1165):StashGrid;

    // Selected storage tab has an ivory rim, the other a muted grey one.
    static int StashWidth(Bitmap tabs){
        int Rim(int x){
            int sum=0;
            for(int i=5;i<36;i+=5)
                sum+=G(tabs,x+i,5)+G(tabs,x+i,38)+G(tabs,x+3,i+2)+G(tabs,x+36,i+2);
            return sum/28;
        }
        int a=Rim(4),b=Rim(68);
        if(Math.Max(a,b)<166 || Math.Min(a,b) is <35 or >135 || Math.Abs(a-b)<85)return 0;
        for(int x=49;x<=62;x+=4)if(G(tabs,x,22)>65)return 0;
        return a>b?106:218;
    }

    // Find both horizontal rims inside a cursor-centred capture, even between scroll stops.
    static Rectangle StashCrop(Point p,int width,bool tall=false){
        if(!StorageArea(tall).Contains(p))return Rectangle.Empty;
        int dx=p.X-StashGrid.Left;
        return dx%(width+6)>=width?Rectangle.Empty:
            new Rectangle(p.X-dx%(width+6)-2,Math.Min(1224,p.Y-107),width+4,216);
    }
    // Older stash counters have dim zeroes. Only accept two-digit agreement.
    static int StashDigits(Bitmap tile,int x,int y){
        var ink=new byte[26*23];
        for(int i=0;i<26;i++)
        for(int j=0;j<23;j++){
            int c=Pixel(tile,x+i,y+j);
            ink[i*23+j]=(byte)Math.Min(c&255,Math.Min((c>>8)&255,(c>>16)&255));
        }
        int n=ReadAmount(tile,x,y,false,120,ink);
        return n>=10 && ReadAmount(tile,x,y,false,130,ink)==n &&
            ReadAmount(tile,x,y,false,110,ink)==n?n:-1;
    }

    static Entry StashRead(Bitmap tile,Rectangle crop,Point p,Entry recent=null,Loot reader=null,
        Func<Rectangle,byte[]> title=null){
        int width=crop.Width-4,best=0,row=-1;
        var area=StorageArea(tile.Tag is Size size && TallHud(size));
        int first=Math.Max(p.Y-105,area.Top)-crop.Top;
        int last=Math.Min(p.Y,area.Bottom-106)-crop.Top;
        for(int y=first;y<=last;y++){
            int score=0;
            for(int i=12;i<100;i+=9)
                score+=Math.Min(70,G(tile,i,y)-G(tile,i,y+5))+
                       Math.Min(70,G(tile,i,y+105)-G(tile,i,y+100));
            if(score>best){best=score;row=y;}
        }
        if(row<0 || best<160)return null;
        // A pulsing gold rim can move the best edge by one pixel. Keep the
        // original anchor until movement exceeds that jitter or the cursor leaves.
        if(recent!=null && recent.bounds.X==crop.Left+2 && recent.bounds.Width==width &&
            recent.bounds.Contains(p) && Math.Abs(recent.bounds.Y-crop.Y-row)<=1)
            row=recent.bounds.Y-crop.Y;
        var bounds=new Rectangle(crop.Left+2,crop.Top+row,width,106);
        var entry=HubItem(tile,bounds,-1,p,recent,row);
        if(reader==null)return entry;
        return reader.ResolveHubHover(tile,bounds,2,row,entry,recent,title);
    }

    // A passing pointer must not select every intervening icon on its way to a recipe.
    bool KeepStashRecipe(Point p,long now,bool overPanel){
        if(overPanel){stashSince=now;stashPause=p;return true;}
        if(p.X<67 || p.X>2505 || p.Y<255 || p.Y>StorageArea(TallHud(preparedDisplay)).Bottom+23)return false;
        if(Math.Abs(p.X-stashPause.X)>8 || Math.Abs(p.Y-stashPause.Y)>8){
            stashPause=p;
            stashSince=now;
        }
        return now-stashSince<280;
    }
    bool ProbeStashHover(){
        var p=GridCursor;
        bool tall=TallHud(preparedDisplay);
        if(!CanPriceInHub || !hud.style.ShowIn(true,false) ||
            (!StorageArea(tall).Contains(p) && stashItem==null))return false;
        stashTabs??=new Bitmap(112,44);
        using(var g=Graphics.FromImage(stashTabs))CaptureRegion(g,50,201,112,44,true);
        int width=StashWidth(stashTabs);
        if(width==0)return false;
        lastHubItem=null;
        var old=stashItem;
        stashItem=null;
        bool panel=old!=null && hover.OnHubRecipe(p);
        if(Control.MouseButtons!=MouseButtons.None && !(panel && Control.MouseButtons==MouseButtons.Left))return true;
        long now=Environment.TickCount64;
        bool same=old!=null && old.bounds.Width==width;
        bool keep=same && hover.Visible && CraftRows(old.item)!=null && !old.bounds.Contains(p) &&
            KeepStashRecipe(p,now,panel);
        if(!keep){stashSince=now;stashPause=p;}
        var source=keep?new Point(old.bounds.Left+53,old.bounds.Top+53):p;
        var crop=StashCrop(source,width,tall);
        if(crop.IsEmpty)return true;
        stashTile??=new Bitmap(222,216);
        stashTile.Tag=scale==1?null:(object)preparedDisplay;
        using(var g=Graphics.FromImage(stashTile))
            CaptureRegion(g,crop.X,crop.Y,crop.Width,crop.Height,true,true);
        var entry=StashRead(stashTile,crop,source,same && now-lastStashRead<=900?old:null,keep?null:this);
        if(entry==null || GetForegroundWindow()!=gameWindow)return true;
        if(keep ? entry.bounds!=old.bounds || entry.item!=old.item : !entry.bounds.Contains(GridCursor))return true;
        if(entry!=old)lastStashRead=now;
        stashItem=entry;
        pulse.Interval=90;
        hoverReason="stash "+entry.item.name+" x"+entry.count;
        hoverGrid="chateau storage";
        hover.Follow(entry,null,true,source,hub:true,stash:true);
        hoverSample=true;
        return true;
    }
}
