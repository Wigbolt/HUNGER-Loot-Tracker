// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    // Selected chest tab. Its frame stays lit while the rows are scrolling.
    static bool TraderStashTab(Bitmap frame){
        if(frame==null || frame.Width<2490 || frame.Height<1440)return false;
        int Chest(int y)=> (G(frame,1359,y)+G(frame,1367,y)+G(frame,1375,y))/3;
        return Chest(105)>190 && G(frame,1350,114)>180 && Chest(114)<160 && Chest(124)<160 &&
               G(frame,1303,105)<215;
    }

    static ShopGrid ReadStashGrid(Bitmap frame){
        if(!TraderStashTab(frame))return null;
        const int top=174,step=152;
        int bottom=frame.Height-108,track=bottom-top;
        // Reject unrelated highlights in the gutter. Bridge only tiny compression gaps.
        bool small=frame.Tag is Size display && DisplayScale(display)<=.5f;
        int first=-1,last=-1,run=-1,end=-1;
        for(int y=top;y<=bottom;y++){
            if(y<bottom){
                int side=Math.Min(G(frame,2467,y),G(frame,2483,y));
                int center=G(frame,2475,y);
                if(center-side>=18 && (small || center>=42)){
                    if(run<0)run=y;
                    end=y;
                    continue;
                }
                if(y-end<5)continue;
            }
            if(run>=0 && end-run>=24){
                if(first>=0)return null;
                first=run;
                last=end;
            }
            run=-1;
        }
        int thumb=last-first+1;
        if(first<0 || thumb<48 || thumb>=track)return null;

        // The thumb includes a fixed grip. Its travel estimates the absolute row,
        // never the final pixel position. The row edges supply that independently.
        const int grip=28;
        double estimate=(first-top)*(double)(track-grip)/(thumb-grip);
        Span<int> score=stackalloc int[step];
        score.Clear();
        for(int y=top+3;y<bottom-109;y++){
            int strength=0;
            for(int x=1315;x<2415;x+=28){
                int upper=G(frame,x,y)-G(frame,x,y-3);
                if(upper<8)continue;
                int lower=G(frame,x,y+105)-G(frame,x,y+108);
                if(lower>=8)strength+=Math.Min(80,Math.Min(upper,lower));
            }
            score[y%step]+=strength;
        }
        int peak=0;
        for(int i=1;i<step;i++)if(score[i]>score[peak])peak=i;
        if(score[peak]<500)return null;
        int phase=(251-peak)%step;
        int scroll=phase+step*(int)Math.Round((estimate-phase)/step);
        // Resampling may put the first row at 252 instead of 251.
        if(first<=top+1 && scroll==-1)scroll=0;
        if(scroll<0 || Math.Abs(scroll-estimate)>45)return null;
        return new(first<=top+1 && scroll<=1?0:scroll,bottom);
    }
}
