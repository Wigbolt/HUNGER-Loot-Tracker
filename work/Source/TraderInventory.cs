// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot
{
    sealed record TraderBid(string Section, int Slot, string Name, int? Badge, int? Copper);

    // Normalized, cached trade frame. Slot IDs are absolute within each section.
    // The Items glyph moves with the rows. Its bright top row, centre and
    // bottom-left cell distinguish it from Equipment and Stowed Weapons.
    static int? TraderScroll(Bitmap frame, int dx=0)
    {
        int x=1302+dx;
        bool Top(int y)=>G(frame,x-12,y)>175 && G(frame,x,y)>175 && G(frame,x+12,y)>175;
        for(int y=668;y>=170;y--)
        {
            if(!Top(y)||Top(y-1)||!Top(y+7))continue;
            // Same lit/dark grid check as loot and inventory. The trader also
            // needs a clear strip above it to measure the scroll position.
            if(G(frame,x,y-3)>140||!Header(frame,x-17,y))continue;
            return scale==.5f && y>=665?0:Math.Max(0,667-y);
        }
        return null;
    }

    // A one-pixel error can leave the centres white but damage prices. Verify
    // both outside edges before accepting a previous alignment.
    static bool ItemsCentered(Bitmap frame,int shift)
    {
        int y=671-shift,left=1290,last=1314;
        while(left>1278&&G(frame,left-1,y)>175)left--;
        while(last<1326&&G(frame,last+1,y)>175)last++;
        return last-left is >=30 and <=37 && Math.Abs(left+last-2*1302)<=1;
    }

    // Locate the three bright squares of Items independently of the display aspect.
    // Return the centre of the printed glyph, not the first matching column.
    static int? ItemsColumn(Bitmap frame)
    {
        int? found=null;
        for(int y=668;y>=170;y-=3)
            for(int x=1302;x<2560-23;x+=4){
                if(G(frame,x,y)<=175||G(frame,x-12,y)<=175||G(frame,x+12,y)<=175)continue;
                if(G(frame,x-23,y)>150||G(frame,x+23,y)>150||G(frame,x,y-10)>150)continue;
                int left=x-12,last=x+12;
                while(left>x-22&&G(frame,left-1,y)>175)left--;
                while(last<x+22&&G(frame,last+1,y)>175)last++;
                if(last-left is <30 or >37)continue;
                int center=(left+last+(last-left>=34?1:0))/2;
                if(TraderScroll(frame,center-1302)==null)continue;
                if(found is int prior && Math.Abs(center-prior)>2)return null;
                found=center;
                x+=32;
            }
        return found;
    }

    static bool VisibleBid(int top)=>top>=174 && top+132<=1340;

    // The gold marker covers the bottom-left empty-slot corner. Require its
    // diamond silhouette and all three remaining inward-facing corner marks.
    static bool MarkedEmptyBag(Bitmap frame,int x,int y)
    {
        bool Gold(int dx,int dy){
            int rgb=Pixel(frame,x+16+dx,y+88+dy);
            int r=(rgb>>16)&255,g=(rgb>>8)&255,b=rgb&255;
            return r>160 && r>g && g>b+30;
        }
        foreach(int sign in (ReadOnlySpan<int>)[-1,1])
            if(!Gold(sign*6,0) || !Gold(0,sign*6) || Gold(sign*7,7) || Gold(sign*7,-7))return false;
        bool Corner(int a,int b,int dx,int dy){
            int arm=0;
            for(int i=1;i<=6;i++){
                if(G(frame,x+a+i*dx,y+b)>75)arm++;
                if(G(frame,x+a,y+b+i*dy)>75)arm++;
            }
            return arm>=9 && G(frame,x+a+5*dx,y+b+5*dy)<=75;
        }
        return Corner(12,12,1,1) && Corner(94,12,-1,1) && Corner(94,94,-1,-1);
    }

    static TraderBid[] ReadTraderInventory(Bitmap frame,int scrollY,TraderFont font=TraderFont.Regular,
        Func<int,Rectangle,Product[],Product> resolveRecipe=null)
    {
        var pix = new TraderPixels(frame, 0, font);
        var text = font==TraderFont.Compact ? TraderText.Compact.Value : TraderText.Instance;
        var bids = new List<TraderBid>();
        void Read(string section, int slot, int column, int top, bool wide = false)
        {
            top-=scrollY;
            if(!VisibleBid(top))return;
            int x = 1302 + 112 * column;
            int width = wide ? 218 : 106;
            if (!Filled(frame, x, top, width)) return;
            bool weak = Edge(frame, x, top, width) < 8 && Edge(frame, x, top - 1, width) < 8 &&
                Edge(frame, x, top + 1, width) < 8;
            if (weak && (scale>=1 || section!="Items" || EmptyCorners(frame,x,top,width)))return;
            var features=SampleIcon(frame,x,top,wide);
            var product = Identify(frame, x, top, features, wide: wide, weakEdge:weak);
            if (!weak && product == null && (font==TraderFont.Compact || (section=="Items" && !pix.Tiny && scale<1)))
                product = Match(frame, x, top - 1, wide);
            if (product == null || product.skin || sharedArt.ContainsKey(product)){
                if(weak || section!="Items")return;
                var family=SharedCandidates(features);
                if(ShopKind(family)!="Recipe")return;
                int? offer=TraderBidPrice(pix,text,x,top,width);
                if(offer is not >0)return;
                // Shared artwork is enough to show the bid, never enough to name a recipe.
                var recipe=resolveRecipe?.Invoke(slot,new(x,top,width,106),family);
                bids.Add(new(section,slot,recipe?.name,null,offer));
                return;
            }
            int? price = TraderBidPrice(pix, text, x, top, wide ? 218 : 106);
            // Equipment and toolbelt silhouettes can match real icons during the opening animation.
            if (price==null && section!="Items" &&
                (EmptyCorners(frame,x,top,width) || scale<1 && !ItemsCentered(frame,scrollY) ||
                 section=="Equipment" && slot==1 && MarkedEmptyBag(frame,x,top)))return;
            if (price==null && (weak || ((pix.Tiny || scale<=.5f) && section!="Items")))return;
            int? badge = TraderQuantity(frame, x, top, wide);
            if (!badge.HasValue && pix.Tiny) badge = SmallBadge(frame, x + width - 32, top + 77);
            if (pix.Tiny && product.max>1) badge=TinyStack(frame,x+width-32,top+77,product.max,badge);
            if (!badge.HasValue && !pix.Tiny && scale<1)
            {
                int votes = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if(dx==0 && dy==0)continue;
                        if (TraderQuantity(frame, x + dx, top + dy, wide) is not int candidate) continue;
                        if (badge.HasValue && badge != candidate) { votes = -100; continue; }
                        badge = candidate;
                        votes++;
                    }
                if (votes < 2) badge = votes == 0 ?
                    TraderSingleBadge(frame, x + width - 32, top + 77) ??
                    ScaledTraderBadge(frame, x + width - 32, top + 77, product) : null;
            }
            // Downsampling a 4K frame also softens the space beside the bag grid.
            if (!badge.HasValue && scale>1 && product.max<=1)
                badge=ScaledTraderBadge(frame, x + width - 32, top + 77, product);
            bids.Add(new TraderBid(section, slot, product.name, badge, price));
        }

        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 10; col++)
                Read("Items", row * 10 + col + 1, col, 723 + row * 152);
        for (int col = 0; col < 9; col++) Read("Equipment", col + 1, col, 480);
        for (int col = 0; col < 8; col += col < 4 ? 2 : 1)
            Read("Toolbelt", col + 1, col, 237, col < 4);
        return bids.ToArray();
    }

    // A trailing digit alone cannot establish that the tens cell is empty.
    static bool ClearTraderTens(Bitmap frame,int left,int top){
        int low=255,high=0,ink=0;
        for(int x=0;x<11;x++)
            for(int y=0;y<23;y++){
                int rgb=Pixel(frame,left+x,top+y);
                int c=Math.Min(rgb&255,Math.Min(rgb>>8&255,rgb>>16&255));
                low=Math.Min(low,c);
                high=Math.Max(high,c);
                if(c>120 && ++ink>=3)return false;
            }
        return low!=high;
    }

    // The tiny font can turn a clipped 2 or 0 into a convincing 1 at several
    // thresholds. Check the original stroke even when the fast reader succeeded.
    static int? TinyStack(Bitmap frame,int left,int top,int maximum,int? badge)
    {
        if(badge is not int value || value<1 || value>maximum)return null;
        int Brightness(int x,int y){
            int c=Pixel(frame,left+x,top+y);
            return Math.Min(c&255,Math.Min(c>>8&255,c>>16&255));
        }
        if(maximum>=10 && value<10 && !ClearTraderTens(frame,left,top))return null;
        bool One(int start,int end){
            int first=end,last=start,rows=0,run=0,longest=0;
            for(int y=0;y<23;y++){
                int light=0,bright=0;
                for(int x=start;x<end;x++){
                    int c=Brightness(x,y);
                    if(c<=120)continue;
                    first=Math.Min(first,x);
                    last=Math.Max(last,x);
                    light++;
                    if(c>150)bright++;
                }
                // A 1 has a narrow, slanted stem with a continuous bright core.
                if(light>5 || bright>4)return false;
                if(light>=2)rows++;
                run=bright>0?run+1:0;
                longest=Math.Max(longest,run);
            }
            return rows>=11 && longest>=10 && last-first is 5 or 6;
        }
        if(value/10==1 && !One(0,12))return null;
        if(value%10==1 && !One(12,26))return null;
        return value;
    }

    // At 720p a bag or key badge can occupy the left of the counter. Try the
    // whole counter first. Only isolate a trailing digit after a clear gap.
    static int? SmallBadge(Bitmap frame,int left,int top,bool bagGlyph=false)
    {
        Span<Point> points = stackalloc Point[26 * 23];
        // A broad single digit next to a verified bag emblem can reach column
        // 10 after resampling. Keep the four-pixel gap even in that case.
        int tail=bagGlyph?10:11;
        for(int start=0;start<=tail;start+=tail){
            int votes=0, value=0;
            for(int threshold=120;threshold<=155;threshold+=5){
                int n=0;
                for(int i=start;i<26;i++)
                    for(int j=0;j<23;j++){
                        int c=Pixel(frame,left+i,top+j);
                        if(Math.Min(c&255,Math.Min((c>>8)&255,(c>>16)&255))>threshold)
                            points[n++]=new Point(i,j);
                    }
                if(n<15)continue;
                int digit=StackDigits(points[..n]);
                if(digit<=0 || (start==0 ? digit<10 : digit>9))continue;
                if(start!=0){
                    int x=points[0].X;
                    if(x<(bagGlyph?10:12))continue;
                    bool clear=true;
                    for(int i=x-4;i<x;i++)
                        for(int j=0;j<23;j++)
                            if(Ink(frame,left+i,top+j))clear=false;
                    if(!clear)continue;
                }
                if(value!=0&&value!=digit)return null;
                value=digit;
                votes++;
            }
            if(votes>=3)return value;
            if(votes>0)return null;
        }
        return null;
    }

    // The compact font thins the single 1. Require its shape at three contrast levels.
    static int? TraderSingleBadge(Bitmap frame, int left, int top)
    {
        Span<Point> points = stackalloc Point[26 * 23];
        int votes = 0;
        for (int threshold = 125; threshold <= 185; threshold += 10)
        {
            int n = 0;
            for (int i = 8; i < 26; i++)
                for (int j = 0; j < 23; j++)
                {
                    int c = Pixel(frame, left + i, top + j);
                    if ((c & 255) > threshold && ((c >> 8) & 255) > threshold && ((c >> 16) & 255) > threshold)
                        points[n++] = new Point(i, j);
                }
            if (n >= 15 && points[0].X >= 12 && Recognize(points[..n], false, true, .80) == 1) votes++;
        }
        return votes >= 3 ? 1 : null;
    }

    static int? TraderBidPrice(TraderPixels pix, TraderText text, int x, int top, int width)
    {
        int? result = null, retry = null;
        // Keep the six candidate rows for a second pass only at reduced scales.
        // If any primary succeeds we can skip every expensive retry.
        const int first = 112, center = 115, lastOffset = 117;
        var lines = !pix.Tiny && scale < 1 ? new TraderPixels.Group[lastOffset-first+1][] : null;
        TraderPixels.Group[] uhdLine=null;
        var groups = new List<TraderPixels.Group>(3);
        for (int y = top + first; y <= top + lastOffset; y++)
        {
            if (pix.Tiny && (y & 1) != 0) continue;
            groups.Clear();
            int left = -1, last = -1, end = x + width - 1;
            for (int col = x + 1; col <= end; col++)
            {
                int ink = 0;
                if (col < end)
                    for (int j = y; j < y + 15; j++) if (pix.Red(col, j) > 94) ink++;
                if (ink < 2 && col < end) continue;
                if (left >= 0 && (col - last >= 8 || col == end))
                {
                    groups.Add(pix.ReadGroup(left, last, y));
                    left = -1;
                }
                if (left < 0) left = col;
                last = col;
            }
            if (groups.Count is < 1 or > 3 ||
                Math.Abs(groups[0].Left + groups[^1].Right - 2 * x - width) > 14) continue;
            var line=groups.ToArray();
            if(pix.NativeUhd && y==top+center)uhdLine=line;
            // A softened glyph on an adjacent row must not veto an exact match.
            // Within each pass conflicting values still mean no quote.
            if (text.PriceAt(pix, y, line, text!=TraderText.Instance) is int copper){
                if (result.HasValue && result != copper) return null;
                result = copper;
            }else if (lines != null) lines[y-top-first] = line;
        }
        if(!result.HasValue && uhdLine!=null)return text.PriceAt(pix,top+center,uhdLine,uhd:true);
        if (result.HasValue || lines == null) return result;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] == null || FallbackPrice(pix,top+first+i,lines[i]) is not int recovered) continue;
            if (retry.HasValue && retry != recovered) return null;
            retry = recovered;
        }
        if (retry.HasValue || lines[center-first] == null) return retry;
        return TraderText.Instance.PriceAt(pix,top+center,lines[center-first],consensus:true);
    }
}
