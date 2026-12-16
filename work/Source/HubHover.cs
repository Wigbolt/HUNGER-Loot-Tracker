// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Hub prices have their own small capture. Never pass this image to Live or Sections.
    Bitmap hubTile;
    Entry lastHubItem;
    long lastHubRead;
    bool HubOnly => reported || hubPaused || AwaitingSpawn;
    bool CanPriceInHub => HubOnly && hoverEnabled.Checked && overlayEnabled &&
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

    static Entry HubItem(Bitmap tile,Rectangle region,int gear,Point cursor,Entry recent=null){
        if(!region.Contains(cursor))return null;
        int x=2,y=2,width=region.Width;
        var bounds=region;
        if(gear<0){
            int dx=cursor.X-region.Left;
            int column=dx>=112?112:0;
            if(!WideSlot(tile,x,y)){
                if(dx-column>=106)return null;
                bounds=new Rectangle(region.Left+column,region.Top,106,106);
                x+=column;
                width=106;
            }
        }
        if(Edge(tile,x,y,width)<(ScaledInput(tile)?11:18) || EmptyCorners(tile,x,y,width) ||
            !Filled(tile,x,y,width))return null;
        bool wide=width==218;
        bool highlighted=HighlightRim(tile,x,y);
        var item=Identify(tile,x,y,IconFeatures(tile,x,y,wide),highlighted:highlighted,wide:wide,
            lockbox:gear<0 && bounds.Left==107 && bounds.Top>=672);
        if(item==null || item.price<=0)return null;
        bool stackable=!wide && (gear<0 || (gear>=2 && gear<6)) &&
            (item.max>1 || item.name.EndsWith("Armour Plate") || item.name.EndsWith("Ampoule"));
        int n=stackable?Amount(tile,x+74,y+77,false):1;
        // Only bridge an unreadable quantity while the same highlighted icon remains.
        if(n<1 && highlighted && recent?.item==item && recent.bounds==bounds)return recent;
        if(n<1 || (item.max>1 && n>item.max))return null;
        return new Entry{item=item,count=n,bounds=bounds,slot=gear<0?1:gear};
    }

    void ProbeHubHover(bool full){
        var recent=lastHubItem;
        lastHubItem=null;
        if(!CanPriceInHub || !hud.style.ShowIn(full,!full) || Control.MouseButtons!=MouseButtons.None)return;
        if(!full && (HubRegion(false,GridCursor,out _).IsEmpty || !Probe(1098,674)))return;
        Calibrate(full);
        var cursor=GridCursor;
        var region=HubRegion(full,cursor,out int gear);
        if(region.IsEmpty)return;
        hubTile??=new Bitmap(222,110);
        hubTile.Tag=scale==1?null:(object)preparedDisplay;
        using(var g=Graphics.FromImage(hubTile))
            CaptureRegion(g,region.X-2,region.Y-2,region.Width+4,110,true,true);
        long now=Environment.TickCount64;
        var entry=HubItem(hubTile,region,gear,cursor,now-lastHubRead<=1200?recent:null);
        if(entry==null || !entry.bounds.Contains(GridCursor) || GetForegroundWindow()!=gameWindow ||
           Control.MouseButtons!=MouseButtons.None)return;
        lastHubItem=entry;
        if(entry!=recent)lastHubRead=now;
        pulse.Interval=90;
        hoverReason="chateau "+entry.item.name+" x"+entry.count;
        hoverGrid=full?"hub inventory":"hub side panel";
        hover.Follow(entry,null,full,cursor);
        hoverSample=true;
    }
}
