// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    Bitmap stashTabs,stashTile;
    Entry stashItem;
    long lastStashRead;
    static readonly Rectangle StashGrid=new(67,275,1114,1002);
    static Rectangle StashBag(bool tall)=>new(1356,175,1114,tall?1250:1130);
    static Rectangle StorageArea(bool tall)=>tall?new Rectangle(67,275,1114,1165):StashGrid;

    // Selected storage tab has an ivory rim, the other a muted grey one.
    static int StashWidth(Bitmap tabs,int dx=0,int dy=0){
        int At(int x,int y)=>G(tabs,x+dx,y+dy);
        int Rim(int x){
            int sum=0;
            for(int i=5;i<36;i+=5)
                sum+=At(x+i,5)+At(x+i,38)+At(x+3,i+2)+At(x+36,i+2);
            return sum/28;
        }
        int a=Rim(4),b=Rim(68);
        if(Math.Max(a,b)<166 || Math.Min(a,b) is <35 or >135 || Math.Abs(a-b)<85)return 0;
        for(int x=49;x<=62;x+=4)if(At(x,22)>65)return 0;
        return a>b?106:218;
    }

    // Find both horizontal rims inside a cursor-centred capture, even between scroll stops.
    static Rectangle StashCrop(Point p,int width,bool tall=false){
        if(StashBag(tall).Contains(p)){
            // Pairs cover a stowed weapon or two single slots even after scrolling.
            int pair=1356+(p.X-1356)/224*224;
            return new Rectangle(pair-2,Math.Min(1224,p.Y-107),222,216);
        }
        if(!StorageArea(tall).Contains(p))return Rectangle.Empty;
        int dx=p.X-StashGrid.Left;
        return dx%(width+6)>=width?Rectangle.Empty:
            new Rectangle(p.X-dx%(width+6)-2,Math.Min(1224,p.Y-107),width+4,216);
    }
    // The game can rescale its own UI while capture remains native. Only
    // retry failed hover reads, leaving ledger and coin recognition alone.
    static int HoverAmount(Bitmap tile,int x,int y){
        int original=Amount(tile,x,y,false);
        if(original>0)return original;
        Span<byte> ink=stackalloc byte[26*23];
        for(int i=0;i<26;i++)
        for(int j=0;j<23;j++){
            int c=Pixel(tile,x+i,y+j);
            ink[i*23+j]=(byte)Math.Min(c&255,Math.Min((c>>8)&255,(c>>16)&255));
        }
        int n=ReadAmount(tile,x,y,false,120,ink);
        if(n>=10 && ReadAmount(tile,x,y,false,130,ink)==n &&
            ReadAmount(tile,x,y,false,110,ink)==n)return n;
        // Blurred strokes can disappear even at 110. Require a consistent
        // pair across the low band and reject competing readings.
        int pair=ReadAmount(tile,x,y,false,100,ink);
        if(pair<10 || ReadAmount(tile,x,y,false,96,ink)!=pair ||
           ReadAmount(tile,x,y,false,102,ink)!=pair)return -1;
        for(int threshold=110;threshold<=150;threshold+=10){
            int other=threshold==120?n:ReadAmount(tile,x,y,false,threshold,ink);
            if(other>0 && other!=pair)return -1;
        }
        return pair;
    }

    static Entry StashRead(Bitmap tile,Rectangle crop,Point p,Entry recent=null,Loot reader=null,
        Func<Rectangle,byte[]> title=null,RawRegion raw=default){
        using var snapshot=new HoverPixels(tile);
        int width=crop.Width-4,best=0,row=-1;
        bool tall=tile.Tag is Size size && TallHud(size);
        bool bag=crop.Left>=1280;
        var area=bag?StashBag(tall):StorageArea(tall);
        int side=bag && p.X>=crop.Left+114?112:0;
        int first=Math.Max(p.Y-105,area.Top)-crop.Top;
        int last=Math.Min(p.Y,area.Bottom-106)-crop.Top;
        for(int y=first;y<=last;y++){
            int score=0;
            for(int i=12+side;i<100+side;i+=9)
                score+=Math.Min(70,G(tile,i,y)-G(tile,i,y+5))+
                       Math.Min(70,G(tile,i,y+105)-G(tile,i,y+100));
            if(score>best){best=score;row=y;}
        }
        if(row<0 || best<160)return null;
        bool WideAt(int y)=>y>=first && y<=last && WideSlot(tile,2,y);
        if(bag && !(WideAt(row) || WideAt(row-1) || WideAt(row+1))){
            width=106;
            if(p.X>=crop.Left+side+108)return null;
        }else side=0;
        // A pulsing gold rim can move the best edge by one pixel. Keep the
        // original anchor until movement exceeds that jitter or the cursor leaves.
        if(recent!=null && recent.bounds.X==crop.Left+2+side && recent.bounds.Width==width &&
            recent.bounds.Contains(p) && Math.Abs(recent.bounds.Y-crop.Y-row)<=1)
            row=recent.bounds.Y-crop.Y;
        var bounds=new Rectangle(crop.Left+2+side,crop.Top+row,width,106);
        var entry=HubItem(tile,bounds,-1,p,recent,row,2+side,raw);
        // A broad weapon rim can peak one row away from the actual artwork.
        // Only accept a nearby match on a comparable edge, never two rivals.
        if(bag && width==218 && entry==null){
            int edge=Edge(tile,2,row,width);
            for(int y=row-1;y<=row+1;y+=2){
                if(y<first || y>last || Edge(tile,2,y,width)*5<edge*4)continue;
                var other=new Rectangle(bounds.X,crop.Top+y,width,106);
                var candidate=HubItem(tile,other,-1,p,null,y);
                if(candidate==null)continue;
                if(entry!=null && candidate.item!=entry.item)return null;
                entry=candidate;
            }
            if(entry!=null)return entry;
        }
        if(reader==null)return entry;
        return reader.ResolveHubHover(tile,bounds,2+side,row,entry,recent,title);
    }

    // At 5120x1440 the two possible bag headers and the stash tabs share a
    // 77-pixel band. Read them together to avoid separate desktop syncs.
    Bitmap wideHubStrip;
    bool ProbeWideHub(out int width){
        wideHubStrip??=new Bitmap(1392,77);
        using(var g=Graphics.FromImage(wideHubStrip))
            CaptureRegion(g,50,168,1392,77,true,origin:Point.Empty);
        inventorySpan=0;
        width=0;
        if(Header(wideHubStrip,38+viewLeft,0))return true;
        if(Header(wideHubStrip,38,0)){
            inventorySpan=preparedDisplay.Width-2560;
            return true;
        }
        width=StashWidth(wideHubStrip,viewLeft,33);
        return false;
    }

    bool ProbeStashHover(int width=-1){
        var p=GridCursor;
        bool tall=TallHud(preparedDisplay);
        bool pricesEnabled=CanPriceInHub && hud.style.ShowIn(true,false);
        if(!pricesEnabled && (!setup.MyStash || !overlayEnabled || !HubOnly || ending))return false;
        if(width<0){
            stashTabs??=new Bitmap(112,44);
            using(var g=Graphics.FromImage(stashTabs))CaptureRegion(g,50,201,112,44,true);
            width=StashWidth(stashTabs);
        }
        if(width==0)return false;
        stashVisible=true;
        storageGeneral=width==106;
        if(!pricesEnabled)return true;
        if(!StorageArea(tall).Contains(p) && !StashBag(tall).Contains(p) && stashItem==null)return true;
        lastHubItem=null;
        var old=stashItem;
        stashItem=null;
        bool panel=old!=null && hover.OnHubRecipe(p);
        if(Control.MouseButtons!=MouseButtons.None && !(panel && Control.MouseButtons==MouseButtons.Left))return true;
        long now=Environment.TickCount64;
        bool same=old!=null && (old.bounds.Left>=1280 || old.bounds.Width==width);
        bool keep=same && panel && hover.OverShortcut && CraftRows(old.item)!=null;
        var source=keep?new Point(old.bounds.Left+53,old.bounds.Top+53):p;
        var crop=StashCrop(source,width,tall);
        if(crop.IsEmpty)return true;
        stashTile??=new Bitmap(222,216);
        stashTile.Tag=scale==1?null:(object)preparedDisplay;
        RawRegion raw;
        using(var g=Graphics.FromImage(stashTile))
            raw=CaptureRegion(g,crop.X,crop.Y,crop.Width,crop.Height,true,true);
        var entry=StashRead(stashTile,crop,source,same && now-lastStashRead<=900?old:null,keep?null:this,raw:raw);
        if(entry==null){
            if(!keep)LogHoverMiss(source.X>=1280?"stash-right":"stash-left",source);
            return true;
        }
        if(GetForegroundWindow()!=gameWindow)return true;
        if(keep ? entry.bounds!=old.bounds || entry.item!=old.item : !entry.bounds.Contains(GridCursor))return true;
        if(entry!=old)lastStashRead=now;
        stashItem=entry;
        pulse.Interval=90;
        hoverReason="stash "+entry.item.name+" x"+entry.count;
        hoverGrid=entry.bounds.Left>=1280?"chateau stash inventory":"chateau storage";
        hover.Follow(entry,null,true,source,hub:true,stash:true);
        hoverSample=true;
        return true;
    }
}
