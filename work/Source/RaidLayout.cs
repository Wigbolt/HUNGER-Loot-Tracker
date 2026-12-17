// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Collections.Generic;

partial class Loot
{
    static bool RaidDisplay(Size s) => DisplayScale(s)>0 && (s.Width*9==s.Height*16 ||
        (s.Width,s.Height) is (1680,1050) or (1728,1080) or (1920,1200) or (2304,1440) or (2560,1600)
        or (1440,1080) or (1600,1200) or (1920,1440) or (2560,1080) or (3440,1440)
        or (3840,1600) or (3840,1080) or (5120,1440));

    static readonly Rectangle PartyArea=new(2058,220,318,24),FooterArea=new(1680,1378,200,20);
    static readonly Rectangle CauseArea=new(1152,700,240,64),LocationArea=new(1152,870,200,24);
    // Keep the 16:9 sampling grid. Only move its origin in physical pixels.
    static Point RaidOrigin(Size size,Rectangle r,int layout)
    {
        float s=DisplayScale(size);
        int dx=size.Width-(int)Math.Round(2560*s),dy=size.Height-(int)Math.Round(1440*s);
        if(layout==0)return new(dx/2,0);
        if(layout==1)return new(dx/2,dy/2);
        bool left=r==ExtractionArea || r==LoadingArea;
        bool right=r==PartyArea || r==FooterArea || r==TimeArea;
        bool bottom=left || r==FooterArea || r==TimeArea || r==QueueArea || r==BarArea ||
            r==CauseArea || r==LocationArea;
        bool top=r==PartyArea || r==LaunchArea || r==SpawnArea;
        return new(left?0:right?dx:dx/2,bottom?dy:top?0:dy/2);
    }

    static IEnumerable<Point> RaidOrigins(Size size,Rectangle r)
    {
        Point first=RaidOrigin(size,r,0);
        yield return first;
        if(size.Width*9==size.Height*16)yield break;
        Point mid=RaidOrigin(size,r,1),edge=RaidOrigin(size,r,2);
        if(mid!=first)yield return mid;
        if(edge!=first && edge!=mid)yield return edge;
    }

    T ReadRaidTile<T>(Rectangle area,Bitmap tile,Func<Bitmap,T> read,T empty=default)
    {
        T result=empty;
        var cmp=EqualityComparer<T>.Default;
        using var g=Graphics.FromImage(tile);
        foreach(var origin in RaidOrigins(preparedDisplay,area)){
            CaptureRegion(g,area.X,area.Y,area.Width,area.Height,true,origin:origin);
            var value=read(tile);
            if(cmp.Equals(value,empty))continue;
            if(!cmp.Equals(result,empty) && !cmp.Equals(result,value))return empty;
            result=value;
        }
        return result;
    }

    T ReadDetail<T>(Rectangle area,Func<Bitmap,T> read)
    {
        using var tile=new Bitmap(area.Width,area.Height);
        return ReadRaidTile(area,tile,read);
    }
}
