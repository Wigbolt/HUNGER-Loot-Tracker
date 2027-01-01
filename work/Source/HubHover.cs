// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Hub prices have their own small capture. Never pass this image to Live or Sections.
    Bitmap hubTile;
    Entry lastHubItem;
    long lastHubRead;
    bool HubOnly => reported || hubPaused || AwaitingSpawn;
    bool CanPriceInHub => HubTools && hoverEnabled.Checked && overlayEnabled &&
        automatic.Checked && hud.locked && Enabled && !ending && !busy;

    // Capture a pair in the bag grid so a two-column sling can be verified too.
    static Rectangle HubRegion(bool full,Point cursor,out int gear){
        for(gear=0;gear<15;gear++){
            var bounds=GearBounds(full,gear);
            if(bounds.Contains(cursor))return bounds;
        }
        gear=-1;
        int left=full?107:1116,top=full?224:731;
        int dx=cursor.X-left,dy=cursor.Y-top;
        if(dx<0 || dy<0 || dx/112>=(full?12:10) || dy/112>=7 || dy%112>=106)
            return Rectangle.Empty;
        var pair=new Rectangle(left+dx/224*224,top+dy/112*112,218,106);
        return pair.Bottom+2<=1440 && pair.Contains(cursor)?pair:Rectangle.Empty;
    }

    // A wide slot also scores as a square on three edges. Require the outer
    // right border and absence of the internal divider before using both halves.
    static bool WideSlot(Bitmap b,int x,int y){
        return x>=0 && y>=0 && x+218<b.Width && y+105<b.Height &&
            !Side(b,x+105,y,-1) && !Side(b,x+112,y,1) && Side(b,x+217,y,-1) &&
            Edge(b,x,y,218)>=18;
    }

    // Re-centre the inner artwork without the animated rim, rarity pip and stack count.
    static double KeyCore(float[] pixels,Product key,int rows=15){
        int n=(rows-5)*12;
        double best=0;
        foreach(var template in key.variants){
            double a=0,b=0,aa=0,bb=0,ab=0;
            for(int y=5;y<rows;y++)
            for(int x=4;x<16;x++){
                int i=y*20+x;
                double p=pixels[i],q=template[i];
                a+=p;b+=q;aa+=p*p;bb+=q*q;ab+=p*q;
            }
            double norm=(aa-a*a/n)*(bb-b*b/n);
            if(norm>0)best=Math.Max(best,(ab-a*b/n)/Math.Sqrt(norm));
        }
        return best;
    }

    static Entry HubItem(Bitmap tile,Rectangle region,int gear,Point cursor,Entry recent=null,int stashY=-1,int stashX=2,RawRegion raw=default){
        if(!region.Contains(cursor))return null;
        int x=2,y=2,width=region.Width;
        var bounds=region;
        if(stashY>=0){y=stashY;x=stashX;}
        else if(gear<0){
            int dx=cursor.X-region.Left;
            int column=dx>=112?112:0;
            if(!WideSlot(tile,x,y)){
                if(dx-column>=106)return null;
                bounds=new Rectangle(region.Left+column,region.Top,106,106);
                x+=column;
                width=106;
            }
        }
        if(!HubFilled(tile,x,y,width))return null;
        bool wide=width==218;
        var features=SampleIcon(tile,x,y,wide);
        return ReadHubItem(tile,x,y,bounds,gear,recent,stashY,raw,wide,features,Batch.Evaluate(features));
    }
    static bool HubFilled(Bitmap tile,int x,int y,int width)=>
        Edge(tile,x,y,width)>=(ScaledInput(tile)?11:18) && !EmptyCorners(tile,x,y,width) && Filled(tile,x,y,width);
    // Single-digit ammunition has a bright horizontal cartridge crossing the
    // tens cell. Require its continuous body, end cap and a clear separator.
    static int CartridgeCount(Bitmap b,int x,int y){
        int Light(int i,int j){
            int c=Pixel(b,x+i,y+j);
            return Math.Min(c&255,Math.Min((c>>8)&255,(c>>16)&255));
        }
        int rows=0;
        for(int j=7;j<=12;j++){
            int i=-11;
            while(i<=5 && Light(i,j)>130)i++;
            if(i==6)rows++;
        }
        if(rows<3)return -1;
        for(int j=0;j<23;j++)
            for(int i=8;i<12;i++)
                if(Light(i,j)>95)return -1;
        int value=-1;
        Span<Point> pts=stackalloc Point[14*23];
        for(int t=110;t<=130;t+=10){
            int n=0,top=23,bottom=0;
            for(int i=12;i<26;i++)
                for(int j=0;j<23;j++)
                    if(Light(i,j)>t){
                        pts[n++]=new Point(i,j);
                        top=Math.Min(top,j);bottom=Math.Max(bottom,j);
                    }
            if(n<20 || bottom-top<11 || top<3 || bottom>20)return -1;
            int digit=Recognize(pts[..n],false,true,.80);
            if(digit<1 || digit>9 || (value>0 && digit!=value))return -1;
            value=digit;
        }
        return value;
    }
    // StackPoints also returns one for fewer than four bright pixels. Replace only
    // that fallback, never an actual digit, and require two aligned cartridge reads.
    static int CheckSingleCartridge(Bitmap tile,int x,int y){
        if(x<11)return 1;
        int digit=CartridgeCount(tile,x,y);
        if(digit==1)return 1;
        if(digit>1 && (x<12 || CartridgeCount(tile,x-1,y)!=digit))return -1;
        Span<byte> ink=stackalloc byte[26*23];
        int bright=0;
        for(int i=0;i<26;i++)
            for(int j=0;j<23;j++){
                int c=Pixel(tile,x+i,y+j);
                byte light=(byte)Math.Min(c&255,Math.Min(c>>8&255,c>>16&255));
                if(light>158 && ++bright>=4)return digit>1?-1:1;
                ink[i*23+j]=light;
            }
        if(digit>1)return digit;
        // A faint two-digit stack lacks a cartridge. Veto a false one without
        // promoting a single lower-threshold reading to an exact quantity.
        return ReadAmount(tile,x,y,false,120,ink)>1?-1:1;
    }
    static Entry ReadHubItem(Bitmap tile,int x,int y,Rectangle bounds,int gear,Entry recent,int stashY,RawRegion raw,
        bool wide,float[] features,float[] scores){
        bool highlighted=HighlightRim(tile,x,y);
        // Both policies rank the same icon. Reapply the container rules to the same scores.
        var item=Identify(tile,x,y,features,highlighted:highlighted,wide:wide,
            lockbox:gear<0 && bounds.Left==107 && bounds.Top>=672,scores:scores);
        if(item==null && stashY>=0){
            // Reuse the container's wide weapon checks and colour-verified gold only.
            var verified=Identify(tile,x,y,features,wide:wide,container:true,scores:scores);
            if(wide || verified?.name=="Gold Coin")item=verified;
        }
        // A wide weapon slot cannot contain a stackable item, even if a
        // slightly displaced sample gives its artwork a convincing score.
        if(item==null || item.price<=0 || (wide && stashY>=0 && item.max>1))return null;
        bool stackable=!wide && (gear<0 || (gear>=2 && gear<6)) &&
            item.max>1;
        int n=stackable?HoverAmount(tile,x+74,y+77):1;
        if(stackable && n<1)n=NearbyCount(tile,x+74,y+77,item,raw);
        if(n==1 && stackable && item.name=="Heavy Ammunition"){
            n=CheckSingleCartridge(tile,x+74,y+77);
            if(n<1)return null;
        }
        if(n<10 && stackable && recent==null && raw.Tile==null && gear<0 && stashY>=0 && tile.Tag is Size {Height:720} &&
            item.name=="Heavy Ammunition"){
            int confirmed=CartridgeCount(tile,x+74,y+77);
            if(n>0 && n!=confirmed)return null;
            n=confirmed;
        }
        // Only bridge an unreadable quantity while the same highlighted icon remains.
        if(CheckedCount(item,n)<1){
            if(highlighted && recent?.item==item && recent.bounds==bounds)return recent;
            return null;
        }
        return new Entry{item=item,count=n,bounds=bounds,slot=gear<0?1:gear};
    }

    // Hold only a confirmed slot whose inner artwork is still present. Reused
    // entries keep their original timestamp. Only a fresh read extends the hold.
    Entry ResolveHubHover(Bitmap tile,Rectangle slot,int x,int y,Entry entry,Entry recent,
        Func<Rectangle,byte[]> title=null){
        if(slot.IsEmpty || (entry!=null && entry.item.name!=KeyLabel))return entry;
        if(Edge(tile,x,y,slot.Width)<(ScaledInput(tile)?11:18) ||
            EmptyCorners(tile,x,y,slot.Width) || !Filled(tile,x,y,slot.Width))return null;
        bool wide=slot.Width==218;
        if(entry==null && recent!=null && recent.bounds==slot && recent.slot>=0 &&
            recent.item.name!=KeyLabel && !sharedArt.ContainsKey(recent.item) &&
            HighlightRim(tile,x,y) && KeyCore(IconFeatures(tile,x,y,wide),recent.item)>.75){
            int n=wide || recent.item.max==1?1:HoverAmount(tile,x+74,y+77);
            if(n==recent.count || CheckedCount(recent.item,n)<1)return recent;
        }
        titleVisited=true;
        if(titleWork?.IsCompleted==false)return entry;
        var ink=title==null?ReadHoverTitle(slot):title(slot);
        if(ink==null)return entry;
        var family=StashFamily(tile,x,y,wide);
        // A validated tooltip can outlast the changing shortlist of icon matches.
        // Reconfirm both the text pixels and the same icon, even for shared art.
        if(slot==titleSlot && titleFamily!=null && SameTitle(ink,titlePixels) &&
            titleWork?.IsCompletedSuccessfully==true){
            var known=ResolveTitle(titleFamily,titleWork.Result);
            if(known!=null && (family!=null && Array.IndexOf(family,known)>=0 ||
                KeyCore(IconFeatures(tile,x,y,wide),known)>.70))family=titleFamily;
        }
        if(family==null)return entry;
        return VerifyTitle(tile,slot,x,y,family,ink,Environment.TickCount64)??entry;
    }

    void ProbeHubHover(bool full){
        var recent=lastHubItem;
        lastHubItem=null;
        if(!CanPriceInHub || !hud.style.ShowIn(full,!full))return;
        var pointer=GridCursor;
        bool onQuest=recent!=null && questLayer?.Following(QuestLootBounds(recent.bounds),Cursor.Position)==true;
        if(onQuest && Control.MouseButtons!=MouseButtons.None){lastHubItem=recent;return;}
        bool following=onQuest || (recent!=null && hover.InHubPath(full,pointer));
        if(Control.MouseButtons!=MouseButtons.None && !(following && hover.OnHubRecipe(pointer) &&
            Control.MouseButtons==MouseButtons.Left))return;
        if(!full && ((!following && HubRegion(false,pointer,out _).IsEmpty) || !Probe(1098,674)))return;
        Calibrate(full);
        var cursor=following?new Point(recent.bounds.Left+53,recent.bounds.Top+53):GridCursor;
        var region=HubRegion(full,cursor,out int gear);
        if(region.IsEmpty)return;
        hubTile??=new Bitmap(222,110);
        hubTile.Tag=scale==1?null:(object)preparedDisplay;
        RawRegion raw;
        using(var g=Graphics.FromImage(hubTile))
            raw=CaptureRegion(g,region.X-2,region.Y-2,region.Width+4,110,true,true);
        long now=Environment.TickCount64;
        if(!onQuest && now-lastHubRead>900){
            if(following)return;
            recent=null;
        }
        Entry entry;
        using(new HoverPixels(hubTile)){
            entry=HubItem(hubTile,region,gear,cursor,recent,raw:raw);
            if(gear<0 && !following){
                var slot=HoveredSquare(full,cursor);
                entry=ResolveHubHover(hubTile,slot,slot.X-region.X+2,2,entry,recent);
            }
        }
        if(entry==null){
            if(!following)LogHoverMiss(full?"inventory":"loot",cursor);
            return;
        }
        if(GetForegroundWindow()!=gameWindow)return;
        if(onQuest){
            if(entry.bounds==recent.bounds && entry.item==recent.item && entry.count>0 && ScanQuestLoot){
                lastHubItem=entry;
                lastHubRead=now;
                AddQuestLoot(entry.bounds,entry.item);
            }
            return;
        }
        if(following){
            if(entry.bounds!=recent.bounds || entry.item!=recent.item || !hover.InHubPath(full,GridCursor))return;
        }else if(!entry.bounds.Contains(GridCursor) || Control.MouseButtons!=MouseButtons.None)return;
        lastHubItem=entry;
        if(entry!=recent)lastHubRead=now;
        if(ScanQuestLoot && !following && entry.count>0)AddQuestLoot(entry.bounds,entry.item);
        pulse.Interval=90;
        hoverReason="chateau "+entry.item.name+" x"+entry.count;
        hoverGrid=full?"hub inventory":"hub side panel";
        hover.Follow(entry,null,full,cursor,hub:true);
        hoverSample=true;
    }
}
