// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Numerics;

partial class Loot {
    // The white capacity badge is right-aligned. These are 16-row column
    // masks for its upright digits, not the italic quantity on an item.
    static class StorageBadge {
        static readonly int[][] digits={
            new[]{8184,32766,57351,49155,57351,32766,16380},
            new[]{0,3,3,65535,65535,0,0},
            new[]{32796,57374,63495,56835,51139,49663,49278},
            new[]{12300,61454,49287,49347,57799,32766,15932},
            new[]{3584,4032,3184,3100,65535,65535,3072},
            new[]{49152,49276,49279,49251,61923,32707,8067},
            new[]{7680,32704,49660,49375,49603,65473,3072},
            new[]{3,49155,16131,4035,511,63,1},
            new[]{15360,32638,49603,49539,50115,32767,7168},
            new[]{248,510,50055,62211,16131,4094,508}
        };
        // Alternate eights have a stronger centre stroke and rounded ends.
        static readonly int[] roundedEight={7704,32638,57831,49347,49347,32638,15900};
        static readonly int[] closedEight={15932,32766,57831,49347,57831,32766,15932};
        static int Distance(ReadOnlySpan<int> ink,int[] mask){
            int errors=0;
            for(int i=0;i<7;i++)errors+=BitOperations.PopCount((uint)(ink[i]^mask[i]));
            return errors;
        }
        static int Match(ReadOnlySpan<int> ink){
            int best=1000,second=1000,result=-1;
            for(int d=0;d<digits.Length;d++){
                int errors=Distance(ink,digits[d]);
                if(errors<best){second=best;best=errors;result=d;}
                else second=Math.Min(second,errors);
            }
            if(best<=12 && second-best>=7)return result;
            int distance=Math.Min(Distance(ink,roundedEight),Distance(ink,closedEight));
            int other=result==8?second:best;
            return distance<=4 && other-distance>=7?8:-1;
        }
        static int Number(ReadOnlySpan<int> ink,int right,out int start){
            int result=0;
            start=right;
            for(int factor=1;factor<=100;factor*=10){
                int left=start-6;
                if(left<6 || ink[left-1]!=0 || ink[left+7]!=0)return -1;
                int digit=Match(ink.Slice(left,7));
                if(digit<0)return -1;
                result+=digit*factor;
                start=left;
                bool gap=true;
                // A scaled leading 1 can end six columns before the next digit.
                for(int i=1;i<=6;i++)if(ink[left-i]!=0)gap=false;
                if(gap)return factor>1 && digit==0?-1:result;
                start-=3;
            }
            return -1;
        }
        public static (int used,int capacity) Read(Bitmap b){
            Span<int> ink=stackalloc int[90];
            for(int x=0;x<ink.Length;x++){
                int bits=0;
                for(int y=0;y<16;y++)if(G(b,1040+x,216+y)<125)bits|=1<<y;
                ink[x]=bits;
            }
            int cap=Number(ink,82,out int first);
            if(cap<=0)return default;
            int slash=first-16;
            // A diagonal stroke, with whitespace on both sides, separates
            // two independent numbers. Never infer capacity from item rows.
            for(int y=0;y<16;y++){
                int center=slash+9-(y+2)*10/22;
                int hits=0;
                for(int x=slash-2;x<first;x++){
                    if((ink[x]&(1<<y))==0)continue;
                    if(Math.Abs(x-center)>2)return default;
                    hits++;
                }
                if(hits is <1 or >3)return default;
            }
            int used=Number(ink,slash-5,out int begin);
            if(used<0 || used>cap)return default;
            for(int x=begin-4;x<=86;x++)
                if(G(b,1040+x,210)<190 || G(b,1040+x,238)<190)return default;
            return (used,cap);
        }
    }
}
