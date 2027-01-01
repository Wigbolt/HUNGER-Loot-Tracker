// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot {
    static StashCell[] ReadStashCells(Bitmap frame,ShopGrid grid,TraderFont font){
        if(frame==null || grid==null || grid.Scroll<0 || grid.Left<0 || grid.Left>frame.Width-1115)return [];
        int bottom=Math.Min(grid.Bottom,frame.Height);
        var cells=new List<StashCell>(90);
        var pix=new TraderPixels(frame,0,font);
        var text=font==TraderFont.Compact ? TraderText.Compact.Value : TraderText.Instance;
        var scaled=pix.Tiny ? new TraderPixels(frame,0,TraderFont.Scaled) : null;
        int first=grid.Scroll/152;
        for(int row=first,y=251-grid.Scroll%152;y+132<=bottom;row++,y+=152){
            if(y<174)continue;
            for(int col=0;col<10;col++){
                int x=grid.Left+112*col,slot=row*10+col+1;
                // The inner stroke of a wide slot can be clearer than the outer
                // border after resampling. A visible divider still wins.
                bool wide=col<9 && !Side(frame,x+112,y,1) && !Side(frame,x+105,y,-1) &&
                    (WideSlot(frame,x,y) || WideSlot(frame,x-1,y) || WideSlot(frame,x-2,y) || WideSlot(frame,x+1,y));
                int width=wide?218:106;
                var bounds=new Rectangle(x,y,width,106);
                if(wide)col++;
                bool filled=Filled(frame,x,y,width);
                bool rim=Edge(frame,x,y,width)>=8;
                if(!filled || !rim){
                    cells.Add(new(slot,bounds,null,!filled && rim && EmptyCorners(frame,x,y,width)));
                    continue;
                }
                var item=Match(frame,x,y,wide);
                if(item==null && (font==TraderFont.Compact || !pix.Tiny && scale<1))
                    item=Match(frame,x,y-1,wide);
                TraderBid bid=null;
                if(item!=null && !item.skin && item.name!=KeyLabel && !sharedArt.ContainsKey(item) &&
                   (TraderBidPrice(pix,text,x,y,width) ??
                    (scaled==null ? null : TraderBidPrice(scaled,text,x,y,width))) is int price && price>0){
                    int? badge=TraderQuantity(frame,x,y,wide);
                    if(pix.Tiny && badge==null && !wide)
                        badge=SmallBadge(frame,x+width-32,y+77);
                    if((pix.Tiny || scale<=.5f) && item.max>1)
                        badge=TinyStack(frame,x+width-32,y+77,item.max,badge);
                    else if(badge==null && (scale<1 || scale>1 && item.max<=1))
                        badge=ScaledTraderBadge(frame,x+width-32,y+77,item);
                    if(badge==null && item.max>1 && (pix.NativeUhd || scale<1 && scale>.5f)){
                        badge=TraderSingleBadge(frame,x+width-32,y+77);
                        if(pix.NativeUhd && item.max>=10 && !ClearTraderTens(frame,x+width-32,y+77))
                            badge=null;
                    }
                    if(item.max==1)badge=1;
                    else if(item.max>1 && badge>item.max)badge=null;
                    bid=new("Stash",slot,item.name,badge,price);
                }
                cells.Add(new(slot,bounds,bid));
            }
        }
        return cells.ToArray();
    }
}
