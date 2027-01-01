// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot
{
    // Normalized local tiles. Text and the surrounding banner must both match.
    static readonly Rectangle DeathArea=new Rectangle(944,512,672,200);
    static readonly Rectangle ExtractionArea=new Rectangle(32,1344,504,84);

    // Monochrome reference samples, row-major, least significant bit first.
    // MORS VINCIT OMNIA, sampled every fourth pixel from (972,601).
    static readonly byte[] deathLetters=Convert.FromBase64String(
        "BAAHDxzAOQ9zYPD4AfAgAOJ4AGAYbtAgAMwwMIEGwxLADMMwggED5jCCBANAgoELJhgQAGIwBxMMGDCHEDQwABYMVBDAgAAQgjmwYKABN4zgAANgYCCDAQYEgBC4AQcDD7JhBgkTAAMDGUwQIADMkA0yGEiwDh7ccAAIfJzAw4MDwIN1OOFzBwAA");
    // EXTRACTION COMPLETE, sampled every third pixel from (53,1381).
    static readonly byte[] extractionLetters=Convert.FromBase64String(
        "HDZ+HAAYfhwGM4CDgTEeBg4fDgIKBBAMEAiECAMgIIIMCgEBAgEHAgIGhAAEQoQBEBAhBIWAAYGDAAMBAkIAAiFCAYiIUIJAQIBAQEKBAEJCAoEgIQFISChBYCFBIAEA");

    static bool MatchesEndText(Bitmap tile,byte[] letters,int x,int y,int width,int height,int step,bool dark)
    {
        int overlap=0,total=0;
        for(int i=0;i<width*height;i++) {
            bool expected=(letters[i>>3] & (1<<(i&7)))!=0;
            int green=tile.GetPixel(x+i%width*step,y+i/width*step).G;
            bool ink=dark ? green<148 : green>=120;
            if(expected) total++;
            if(ink) total++;
            if(expected && ink) overlap++;
        }
        return 2*overlap>=.75*total;
    }

    // Resampling thin strokes can erase the label under a fixed brightness
    // threshold. Compare the grey levels with the existing packed ink mask.
    static double TextCorrelation(Bitmap tile,ReadOnlySpan<byte> mask,int x,int y,int w,int h,
                                  int step=1,int pad=0)
    {
        double sum=0,square=0,ink=0,lit=0,n=(w+2*pad)*(h+2*pad);
        for(int j=-pad;j<h+pad;j++)for(int i=-pad;i<w+pad;i++){
            int v=tile.GetPixel(x+i*step,y+j*step).G;
            sum+=v;
            square+=v*v;
            int k=j*w+i;
            if((uint)i<w && (uint)j<h && (mask[k>>3]&(1<<(k&7)))!=0){ink++;lit+=v;}
        }
        double variance=square-sum*sum/n;
        if(variance<n*100 || ink==0 || ink==n)return 0;
        return (lit-ink*sum/n)/Math.Sqrt(variance*ink*(1-ink/n));
    }

    static bool IsDeathScreen(Bitmap tile)
    {
        if(tile==null || tile.Size!=DeathArea.Size) return false;
        int hits=0;
        for(int x=36;x<636;x+=50) {
            var top=tile.GetPixel(x,24);
            var bottom=tile.GetPixel(x,177);
            if(top.R>90 && top.R>top.G+24 && top.R>top.B+16 &&
               bottom.R>90 && bottom.R>bottom.G+24 && bottom.R>bottom.B+16 &&
               tile.GetPixel(x,60).G<65 && tile.GetPixel(x,140).G<65) hits++;
        }
        return hits>=10 && (MatchesEndText(tile,deathLetters,28,89,155,7,4,false) ||
            (Native1050(tile) && MatchesEndText(tile,death1050,28,89,155,7,4,false)));
    }

    static bool IsExtractionScreen(Bitmap tile)
    {
        if(tile==null || tile.Size!=ExtractionArea.Size) return false;
        int hits=0;
        for(int y=16;y<=68;y+=52)
            for(int x=20;x<500;x+=40) {
                var c=tile.GetPixel(x,y);
                if(c.R>180 && c.G>165 && c.R>c.B+30 && c.G>c.B+18) hits++;
            }
        return hits>=21 && (MatchesEndText(tile,extractionLetters,21,37,151,5,3,true) ||
            MatchesEndText(tile,tallExtract,21,37,151,5,3,true));
    }
}
