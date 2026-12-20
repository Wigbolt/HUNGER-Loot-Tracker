// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Numerics;

partial class Loot {
    sealed class GlyphRows {
        internal readonly List<Point> Source;
        internal readonly ulong[] Rows=new ulong[30];
        internal readonly int Height;
        internal readonly bool Valid;
        internal GlyphRows(List<Point> source){
            Source=source;
            foreach(var p in source){
                if((uint)p.X>=62 || (uint)p.Y>=30)return;
                ulong bit=2UL<<p.X;
                if((Rows[p.Y]&bit)!=0)return;
                Rows[p.Y]|=bit;
                Height=Math.Max(Height,p.Y+1);
            }
            Valid=true;
        }
    }
    [ThreadStatic] static Dictionary<int,GlyphRows> packed;
    static int Recognize(List<Point> pts,bool money,bool single=false)=>
        Recognize(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pts),money,single);
    static int Recognize(ReadOnlySpan<Point> pts,bool money,bool single=false,double minimum=.74){
        if(pts.Length==0)return -1;
        int left=int.MaxValue,top=int.MaxValue;
        foreach(var p in pts){left=Math.Min(left,p.X);top=Math.Min(top,p.Y);}
        Span<ulong> mask=stackalloc ulong[32];
        mask.Clear();
        foreach(var p in pts){
            int x=p.X-left,y=p.Y-top;
            if((uint)x>=62 || (uint)y>=30)return minimum>.74?-1:SlowDigits(pts,money,single);
            mask[y+1]|=2UL<<x;
        }
        packed??=new();
        int answer=-1;
        double best=minimum;
        foreach(var entry in glyphs){
            if((entry.Key>=100)!=money || (!money && (single?entry.Key>=10:entry.Key==0)))continue;
            if(!packed.TryGetValue(entry.Key,out var g)||g.Source!=entry.Value)
                packed[entry.Key]=g=new GlyphRows(entry.Value);
            if(!g.Valid)return minimum>.74?-1:SlowDigits(pts,money,single);
            int total=pts.Length+entry.Value.Count;
            if(2*Math.Min(pts.Length,entry.Value.Count)<=best*total)continue;
            int hits=0;
            for(int dy=0;dy<3;dy++){
                int a=0,b=0,c=0;
                for(int i=0;i<g.Height;i++){
                    var row=g.Rows[i];var seen=mask[i+dy];
                    a+=BitOperations.PopCount((row>>1)&seen);
                    b+=BitOperations.PopCount(row&seen);
                    c+=BitOperations.PopCount((row<<1)&seen);
                }
                hits=Math.Max(hits,Math.Max(a,Math.Max(b,c)));
            }
            double score=2.0*hits/total;
            if(score>best){best=score;answer=entry.Key%100;}
        }
        return answer;
    }
}
