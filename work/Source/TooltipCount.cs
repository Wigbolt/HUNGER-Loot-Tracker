// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Numerics;

partial class Loot {
    // Hover only. Keep uncertain reads out of the raid ledger. Never turn a
    // clipped stack into a single item, or accept conflicting nearby digits.
    static int NearbyCount(Bitmap tile,int x,int y,Product item,RawRegion raw=default){
        if(!ScaledInput(tile) || item.max<=1 || x<1 || y<1 ||
           x+26>=tile.Width || y+23>=tile.Height)return -1;
        int votes=0,value=-1;
        // One source pixel is not one normalized pixel at 1080p. Reuse the
        // original crop to avoid further blur or additional desktop captures.
        using var sample=raw.Tile!=null && scale<1?new Bitmap(26,23){Tag=tile.Tag}:null;
        for(int dx=-1;dx<=1;dx++)
        for(int dy=-1;dy<=1;dy++){
            if(dx==0 && dy==0)continue;
            int n;
            if(sample==null)n=Amount(tile,x+dx,y+dy,false);
            else{
                var dest=raw.Destination;
                dest.Offset(dx/scale-x,dy/scale-y);
                using(var g=Graphics.FromImage(sample))Resample(g,raw.Tile,dest);
                n=Amount(sample,0,0,false);
            }
            if(n<1)continue;
            if(n==1 || n>item.max || (votes>0 && n!=value))return -1;
            value=n;
            votes++;
        }
        return votes>=2?value:-1;
    }
    // Single digits from the white quantity badge in the normalized English title.
    // Unknown shapes and wider, multi-digit badges must remain unpriced.
    static readonly (int value,int[] rows)[] badgeDigits={
        (2,new[]{248,252,510,462,398,462,448,192,224,224,96,112,48,56,24,60,508,510}),
        (3,new[]{248,508,508,396,396,384,384,448,240,240,480,448,384,896,396,508,508,248}),
        (4,new[]{224,224,240,240,248,248,236,236,238,230,510,510,510,224,224,224,224,224}),
        (5,new[]{504,504,56,24,28,28,60,252,252,480,448,448,448,448,480,240,254,126}),
        (9,new[]{248,508,508,924,924,908,908,924,988,508,504,496,448,192,224,96,112,56})
    };

    // Sample only the captured loot panel. An off-panel or clipped badge
    // cannot renew a masked counter, even if the previous price was correct.
    static bool TooltipConfirmsStack(Bitmap frame,Rectangle slot,int expected){
        if(expected is <2 or >9)return false;
        var title=TitleRegion(slot);
        int width=Math.Min(title.Width,Math.Min(1006,frame.Width)-title.Left);
        if(width<48 || title.Bottom>frame.Height)return false;
        Span<byte> ink=stackalloc byte[TitleWidth*TitleHeight];
        ink.Clear();
        for(int y=0;y<TitleHeight;y++)
            for(int x=0;x<width;x++)ink[y*TitleWidth+x]=(byte)G(frame,title.X+x,title.Y+y);
        return BadgeCount(ink,expected)==expected;
    }

    static int BadgeCount(ReadOnlySpan<byte> ink,int expected=0){
        if(ink.Length!=TitleWidth*TitleHeight)return -1;
        int left=-1,right=-1;
        for(int x=0;x<TitleWidth;x++){
            int white=0;
            for(int y=0;y<TitleHeight;y++)if(ink[y*TitleWidth+x]>=180)white++;
            if(white<23)continue;
            if(left<0)left=x;
            right=x;
        }
        if(left<12 || right>=TitleWidth-2 || right-left+1 is <34 or >43)return -1;
        int mid=(left+right)/2;
        // Require the multiplication sign on the left and a gap before the digit.
        int cross=0,gap=0;
        Span<int> rows=stackalloc int[28];
        for(int y=5;y<33;y++){
            int pos=y*TitleWidth+mid;
            for(int x=-11;x<=-2;x++)if(ink[pos+x]<144)cross++;
            if(ink[pos]<144)gap++;
            int bits=0;
            for(int x=0;x<11;x++)if(ink[pos+1+x]<144)bits|=1<<x;
            rows[y-5]=bits;
        }
        if(cross is <18 or >65 || gap>2)return -1;
        double best=0,second=0;
        int value=-1;
        foreach(var digit in badgeDigits){
            double score=0;
            for(int dy=3;dy<=7;dy++)
            for(int dx=0;dx<=2;dx++){
                int hits=0,total=0;
                for(int y=0;y<rows.Length;y++){
                    uint a=(uint)rows[y]<<1;
                    uint b=(uint)(y-dy)<digit.rows.Length?(uint)digit.rows[y-dy]<<dx:0;
                    hits+=BitOperations.PopCount(a&b);
                    total+=BitOperations.PopCount(a)+BitOperations.PopCount(b);
                }
                score=Math.Max(score,2.0*hits/total);
            }
            if(score>best){second=best;best=score;value=digit.value;}
            else second=Math.Max(second,score);
        }
        if(best>=.86 && best-second>=.07)return value;
        // Thin rasterization of 4. Only verify an existing count, never infer one.
        if(expected==4 && (value==4 || best<.75)){
            ReadOnlySpan<int> thin=[384,448,448,480,480,432,432,408,408,392,396,1020,1020,384,384,384,384,384];
            for(int dy=3;dy<=7;dy++){
                int errors=0;
                for(int y=0;y<rows.Length;y++)
                    errors+=BitOperations.PopCount((uint)(rows[y]^((uint)(y-dy)<thin.Length?thin[y-dy]:0)));
                if(errors<=6)return 4;
            }
        }
        return -1;
    }
}
