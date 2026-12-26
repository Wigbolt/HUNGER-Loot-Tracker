// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;

partial class Loot {
    sealed class GlyphRows {
        internal readonly List<Point> Source;
        internal readonly ulong[] Rows=new ulong[15];
        internal readonly int Height,Value;
        internal readonly bool Valid;
        internal GlyphRows(int key,List<Point> source){
            Value=key%100;
            Source=source;
            foreach(var p in source){
                // Two rows per popcount. Leave both outer bits of each
                // 32-bit lane empty so the horizontal shifts cannot bleed.
                if((uint)p.X>=30 || (uint)p.Y>=30)return;
                int index=p.Y/2;
                ulong bit=2UL<<(p.X+(p.Y%2)*32);
                if((Rows[index]&bit)!=0)return;
                Rows[index]|=bit;
                Height=Math.Max(Height,index+1);
            }
            Valid=true;
        }
    }
    // Keep insertion order for equal scores. Publish only after all overrides
    // have loaded so background readers cannot see a half-updated dictionary.
    sealed record DigitSets(GlyphRows[] Money,GlyphRows[] Single,GlyphRows[] Stacks);
    static volatile DigitSets digitSets=new([],[],[]);
    static void PrepareDigits(){
        var money=new List<GlyphRows>();
        var single=new List<GlyphRows>();
        var stacks=new List<GlyphRows>();
        foreach(var (key,points) in glyphs){
            var g=new GlyphRows(key,points);
            if(key>=100)money.Add(g);
            else{
                if(key<10)single.Add(g);
                if(key!=0)stacks.Add(g);
            }
        }
        digitSets=new(money.ToArray(),single.ToArray(),stacks.ToArray());
    }
    static int Recognize(List<Point> pts,bool money,bool single=false)=>
        Recognize(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(pts),money,single);
    static int Recognize(ReadOnlySpan<Point> pts,bool money,bool single=false,double minimum=.74,bool requireAllInk=false){
        if(pts.Length==0)return -1;
        var sets=digitSets;
        var templates=money?sets.Money:single?sets.Single:sets.Stacks;
        int left=int.MaxValue,top=int.MaxValue;
        foreach(var p in pts){left=Math.Min(left,p.X);top=Math.Min(top,p.Y);}
        Span<uint> mask=stackalloc uint[32];
        mask.Clear();
        foreach(var p in pts){
            int x=p.X-left,y=p.Y-top;
            if((uint)x>=62 || (uint)y>=30)return minimum>.74 || requireAllInk?-1:SlowDigits(pts,templates);
            // No packed template can overlap a point beyond column 30.
            // Still include those points in the score denominator.
            if(x<=30)mask[y+1]|=2U<<x;
        }
        int answer=-1;
        double best=minimum;
        foreach(var g in templates){
            if(!g.Valid)return minimum>.74 || requireAllInk?-1:SlowDigits(pts,templates);
            int total=pts.Length+g.Source.Count;
            if(2*Math.Min(pts.Length,g.Source.Count)<=best*total)continue;
            int hits=0;
            for(int dy=0;dy<3;dy++){
                var pairs=MemoryMarshal.Cast<uint,ulong>(mask[dy..]);
                int a=0,b=0,c=0;
                for(int i=0;i<g.Height;i++){
                    var row=g.Rows[i];var seen=pairs[i];
                    a+=BitOperations.PopCount((row>>1)&seen);
                    b+=BitOperations.PopCount(row&seen);
                    c+=BitOperations.PopCount((row<<1)&seen);
                }
                hits=Math.Max(hits,Math.Max(a,Math.Max(b,c)));
            }
            double score=2.0*hits/total;
            if(score>best){
                best=score;
                answer=requireAllInk && hits!=pts.Length ? -1 : g.Value;
            }
        }
        return answer;
    }
}
