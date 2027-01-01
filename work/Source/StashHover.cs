// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    Bitmap stashTabs,stashTile;
    Entry stashItem,questOnlyHover;
    long lastStashRead;
    static readonly Rectangle StashGrid=new(67,275,1114,1016);
    static Rectangle StashBag(bool tall)=>new(1356,175,1114,tall?1250:1130);
    static Rectangle StorageArea(bool tall,int viewport)=>viewport>StashGrid.Height?new Rectangle(67,275,1114,viewport):
        tall?new Rectangle(67,275,1114,1165):StashGrid;

    // Selected storage tab has an ivory rim, the other a muted grey one.
    static int StashWidth(Bitmap tabs,int dx=0,int dy=0)=>Math.Max(0,StashSelection(tabs,dx,dy));
    const int SwitchingStorage=-2;
    // Outside the normal Château path the tab rims alone can match scenery.
    // The grid icon has five dark centres and four lighter ones, even on the inactive tab.
    static int RecoveryTab(Bitmap tabs){
        int width=StashSelection(tabs);
        if(width==0)return 0;
        int light=G(tabs,13,21)+G(tabs,31,21)+G(tabs,22,30)+G(tabs,31,30);
        int dark=G(tabs,13,12)+G(tabs,22,12)+G(tabs,31,12)+G(tabs,22,21)+G(tabs,13,30);
        int rim=G(tabs,22,5)+G(tabs,22,38);
        return rim>=100 && light*3>=rim*4 && dark<light?width:0;
    }

    struct StashEvidence {
        int tab;
        long seen;
        public bool Confirmed {get;private set;}
        public bool Switching=>Confirmed && tab==SwitchingStorage;
        public bool Observe(int width,long now,bool reused){
            // A crossfade with a verified grid keeps the tools, never a grid read.
            // It cannot open storage or settle the next tab on a reused frame.
            if(width==SwitchingStorage){
                if(Confirmed)tab=width;
                else this=default;
                return Confirmed;
            }
            if(Switching && width>0){
                if(!reused)tab=width;
                return true;
            }
            // Only the two opening samples must be fresh and close together.
            // DXGI can reuse the same confirmed tab indefinitely on a static screen.
            if(Confirmed && width==tab)return true;
            bool same=width>0 && width==tab && now-seen<750;
            if(!same)this=default;
            if(!reused && width>0){
                Confirmed=same;
                tab=width;
                seen=now;
            }
            return Confirmed;
        }
    }
    StashEvidence stashEvidence;
    long nextStashCheck;
    // This grants access to the Château tools only. Never change the raid lifecycle.
    bool HubTools=>HubOnly || (stashVisible && stashEvidence.Confirmed);
    bool StorageAvailable=>stashVisible && setup.MyStash && HubTools;
    bool RecoverStash(bool raidPanel,long now){
        if(raidPanel || !setup.MyStash || !overlayEnabled){
            stashEvidence=default;
            return false;
        }
        if(now<nextStashCheck)return false;
        // Request only the small tab strip on an idle raid probe. No desktop
        // fallback or stale pixels if DXGI hasn't committed that crop yet.
        if(wideFrame!=null && !wideFrame.Request(PanelRecognition.Stash,new Point(viewLeft,0))){
            stashEvidence=default;
            return false;
        }
        ReadStashTabs();
        int width=RecoveryTab(stashTabs);
        nextStashCheck=width==0?now+350:0;
        if(!stashEvidence.Observe(width,now,hubPerf.Source=="reuse"))return false;
        stashVisible=true;
        return ProbeStashHover(stashEvidence.Switching?SwitchingStorage:width);
    }
    void ReadStashTabs(){
        stashTabs??=new Bitmap(112,44);
        using var g=Graphics.FromImage(stashTabs);
        CaptureRegion(g,50,201,112,44,true);
    }
    static int StashSelection(Bitmap tabs,int dx=0,int dy=0){
        int At(int x,int y)=>G(tabs,x+dx,y+dy);
        int Rim(int x){
            int sum=0;
            for(int i=5;i<36;i+=5)
                sum+=At(x+i,5)+At(x+i,38)+At(x+3,i+2)+At(x+36,i+2);
            return sum/28;
        }
        int a=Rim(4),b=Rim(68);
        int bright=Math.Max(a,b),dim=Math.Min(a,b);
        if(bright<166 || dim<35)return 0;
        bool DarkGap(int y){
            for(int x=49;x<=62;x+=4)if(At(x,y)>65)return false;
            return true;
        }
        // A pointer over the edge of the button can extend into the divider.
        bool covered=!DarkGap(22);
        if(covered && !(DarkGap(5) && DarkGap(38)))return 0;
        bool switching=bright<210 && dim>=145 && bright-dim<42;
        if(covered || dim>135 || bright-dim<85){
            // Hover lights the inactive button without changing the selected tab.
            // Require an ivory selection and the dark cells of the 3x3 grid.
            // During a crossfade neither tab is safe to use.
            if(!switching && (bright<210 || dim>195 || bright-dim<42))return 0;
            int cells=0;
            for(int y=12;y<=30;y+=9)
                for(int x=13;x<=31;x+=9)
                    if(At(x,y)<a-34)cells++;
            if(cells<5)return 0;
            if(switching)return SwitchingStorage;
        }
        return a>b?106:218;
    }

    // Find both horizontal rims inside a cursor-centred capture, even between scroll stops.
    static Rectangle StashCrop(Point p,int width,bool tall=false,int viewport=0,int left=67){
        if(StashBag(tall).Contains(p)){
            // Pairs cover a stowed weapon or two single slots even after scrolling.
            int pair=1356+(p.X-1356)/224*224;
            return new Rectangle(pair-2,Math.Min(1224,p.Y-107),222,216);
        }
        var area=StorageArea(tall,viewport);
        area.X=left;
        if(!area.Contains(p))return Rectangle.Empty;
        int dx=p.X-left;
        return dx%(width+6)>=width?Rectangle.Empty:
            new Rectangle(p.X-dx%(width+6)-2,Math.Min(Math.Max(1224,viewport+208),p.Y-107),width+4,216);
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
        var area=bag?StashBag(tall):StorageArea(tall,tile.Tag is Size display?StorageViewport(display):0);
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
        if(!bag && (crop.Left+2-StashGrid.Left)%(width+6)!=0){
            int pairs=0;
            for(int j=row+15;j<row+96;j+=20)
                if(G(tile,2,j)>G(tile,0,j)+18 && G(tile,width+1,j)>G(tile,width+3,j)+18)pairs++;
            if(pairs<3)return null;
        }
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
        width=StashSelection(wideHubStrip,viewLeft,33);
        return false;
    }

    bool ProbeStashHover(int width=-1){
        var p=GridCursor;
        bool tall=TallHud(preparedDisplay);
        bool pricesEnabled=CanPriceInHub && hud.style.ShowIn(true,false);
        if(!pricesEnabled && (!setup.MyStash || !overlayEnabled || !HubTools || ending))return false;
        if(width==-1){
            ReadStashTabs();
            width=StashSelection(stashTabs);
        }
        // Stay in Château during the fade, without capturing either grid.
        if(width==SwitchingStorage){stashItem=null;return true;}
        if(width==0)return false;
        stashVisible=true;
        storageGeneral=width==106;
        // A tooltip can hide the scrollbar even when price popups are off.
        // In that case only read the left icon, without OCR or pricing UI.
        if(!pricesEnabled && (!QuestMarkersActive || MarkersPaused || p.X>=1280))return true;
        int viewport=StorageViewport(preparedDisplay);
        int left=storageScan?.HoverLeft(width)??StashGrid.Left;
        var crop=StashCrop(p,width,tall,viewport,left);
        if(stashItem==null && crop.IsEmpty)return true;
        lastHubItem=null;
        var old=stashItem;
        stashItem=null;
        bool panel=pricesEnabled && old!=null && hover.OnHubRecipe(p);
        if(Control.MouseButtons!=MouseButtons.None && !(panel && Control.MouseButtons==MouseButtons.Left))return true;
        long now=Environment.TickCount64;
        bool same=old!=null && (old.bounds.Left>=1280 || old.bounds.Width==width);
        bool keep=same && panel && hover.OverShortcut && CraftRows(old.item)!=null;
        var source=keep?new Point(old.bounds.Left+53,old.bounds.Top+53):p;
        if(keep)crop=StashCrop(source,width,tall,viewport,left);
        if(crop.IsEmpty)return true;
        stashTile??=new Bitmap(222,216);
        stashTile.Tag=scale==1 && viewport==1016?null:(object)preparedDisplay;
        RawRegion raw;
        using(var g=Graphics.FromImage(stashTile))
            raw=CaptureRegion(g,crop.X,crop.Y,crop.Width,crop.Height,true,true,extended:true);
        var entry=StashRead(stashTile,crop,source,pricesEnabled && same && now-lastStashRead<=900?old:null,keep || !pricesEnabled?null:this,raw:raw);
        if(entry==null){
            if(pricesEnabled && !keep)LogHoverMiss(source.X>=1280?"stash-right":"stash-left",source);
            return true;
        }
        if(GetForegroundWindow()!=gameWindow)return true;
        if(keep ? entry.bounds!=old.bounds || entry.item!=old.item : !entry.bounds.Contains(GridCursor))return true;
        if(!pricesEnabled){questOnlyHover=entry;return true;}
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
