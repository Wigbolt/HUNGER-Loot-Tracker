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
        // A rounded native six has a broader lower bowl than the narrow variant.
        static readonly int[] roundedSix={16256,32752,57852,49359,57795,32704,16128};
        // At reduced scale the lower bowl of a 6 can cover both outer columns.
        static readonly int[] scaledSix={16256,65520,62462,49375,57799,65473,32640};
        // The 2160p badge has a wider pitch and a different subpixel phase.
        static readonly int[] highTwo={49182,61471,64515,52995,50151,49407,16444};
        static readonly int[] highFour={1920,2016,1656,1550,32767,65535,1536};
        static readonly int[] highFive={24576,49279,49279,24803,32739,16323,3840};
        static int Distance(ReadOnlySpan<int> ink,int[] mask){
            int errors=0;
            for(int i=0;i<7;i++)errors+=BitOperations.PopCount((uint)(ink[i]^mask[i]));
            return errors;
        }
        static int Match(ReadOnlySpan<int> ink,bool scaled,bool wide=false){
            int best=1000,second=1000,result=-1;
            for(int d=0;d<digits.Length;d++){
                int errors=Distance(ink,digits[d]);
                if(wide && d is 2 or 4 or 5)
                    errors=Math.Min(errors,Distance(ink,d==2?highTwo:d==4?highFour:highFive));
                if(d==6){
                    int alternate=Distance(ink,scaled?scaledSix:roundedSix);
                    if(scaled || alternate<=4)errors=Math.Min(errors,alternate);
                }
                if(errors<best){second=best;best=errors;result=d;}
                else second=Math.Min(second,errors);
            }
            int distance=Math.Min(Distance(ink,roundedEight),Distance(ink,closedEight));
            int other=result==8?second:best;
            // A blurred eight can look like zero if the centre stroke breaks.
            if(best<=12 && second-best>=7 && (!scaled || result==8 || distance-best>=7))return result;
            if(distance<=4 && other-distance>=7)return 8;
            // At smaller scales require all three bars, two open counters and
            // a larger lead over every other digit before accepting a soft edge.
            const int bars=0b1100000011000011,holes=0b0001111000011000;
            return scaled && distance<=8 && other-distance>=12 && (ink[3]&(bars|holes))==bars?8:-1;
        }
        // A resampled stroke may bleed one column into the two-column gap.
        // Only accept a sparse extension of the adjacent stroke, never detached ink.
        static bool Edge(int spill,int stroke)=>BitOperations.PopCount((uint)spill)<=4 && (spill&~stroke)==0;
        static int Number(ReadOnlySpan<int> ink,int right,bool scaled,out int start){
            int result=0;
            start=right;
            for(int factor=1;factor<=100;factor*=10){
                int left=start-6;
                if(left<6)return -1;
                int before=ink[left-1],after=ink[left+7];
                if((before|after)!=0 && (!scaled || before!=0 && after!=0 ||
                    !Edge(before,ink[left]) || !Edge(after,ink[left+6]) ||
                    before!=0 && ink[left-2]!=0 || after!=0 && ink[left+8]!=0))return -1;
                int digit=Match(ink.Slice(left,7),scaled);
                if(digit<0)return -1;
                result+=digit*factor;
                start=left;
                bool gap=true;
                // A scaled leading 1 can end six columns before the next digit.
                for(int i=2;i<=6;i++)if(ink[left-i]!=0)gap=false;
                if(gap)return factor>1 && digit==0?-1:result;
                start-=3;
            }
            return -1;
        }
        public static (int used,int capacity) Read(Bitmap b){
            bool scaled=ScaledInput(b);
            var result=ReadLayout(b,scaled,false);
            if(result.capacity>0 || !scaled || b.Tag is not Size size || DisplayScale(size)!=1.5f)return result;
            return ReadLayout(b,true,true);
        }
        static (int used,int capacity) ReadLayout(Bitmap b,bool scaled,bool wide){
            Span<byte> shades=stackalloc byte[90*16];
            for(int x=0;x<90;x++)
                for(int y=0;y<16;y++)shades[x*16+y]=(byte)G(b,1040+x,(wide?217:216)+y);
            // A dim capture lowers both the white margin and the antialiased strokes.
            // Normalize to the low end of a bright badge and require threshold agreement.
            int white=G(b,1120,210);
            int dim=white is >=160 and <190?white:0;
            if(dim!=0)
                for(int i=0;i<shades.Length;i++)shades[i]=(byte)Math.Min(255,shades[i]*(scaled?210:255)/dim);
            var primary=ReadAt(b,shades,scaled,125,dim,wide);
            if(!wide && dim==0 && (!scaled || primary.capacity>0))return primary;
            var result=primary;
            // Scaling blurs the ink. Require the complete badge at two adjacent
            // thresholds and reject any competing reading before falling back to OCR.
            int previous=0;
            bool agreed=false;
            for(int threshold=110;threshold<=150;threshold+=5){
                var next=threshold==125?primary:ReadAt(b,shades,scaled,threshold,dim,wide);
                if(next.capacity==0)continue;
                if(result.capacity!=0 && result!=next)return default;
                if(threshold==previous+5)agreed=true;
                result=next;
                previous=threshold;
            }
            return agreed?result:default;
        }
        // Only retry a full three-by-three badge. Keep all gutters clear.
        static int WideNumber(ReadOnlySpan<int> ink,int start){
            int n=0;
            for(int i=0;i<3;i++,start+=10){
                if((ink[start-2]|ink[start-1]|ink[start+7]|ink[start+8])!=0)return -1;
                int digit=Match(ink.Slice(start,7),true,true);
                if(digit<0 || i==0 && digit==0)return -1;
                n=n*10+digit;
            }
            return n;
        }
        static (int used,int capacity) ReadAt(Bitmap b,ReadOnlySpan<byte> shades,bool scaled,int threshold,int dim,bool wide){
            Span<int> ink=stackalloc int[90];
            for(int x=0;x<ink.Length;x++){
                int bits=0;
                for(int y=0;y<16;y++)if(shades[x*16+y]<threshold)bits|=1<<y;
                ink[x]=bits;
            }
            int first=56,begin=5;
            int cap=wide?WideNumber(ink,first):Number(ink,82,scaled,out first);
            if(cap<=0)return default;
            int slash=first-(wide?18:16);
            // A diagonal stroke, with whitespace on both sides, separates
            // two independent numbers. Never infer capacity from item rows.
            for(int y=0;y<16;y++){
                int center=slash+9-(y+2)*10/22;
                int hits=0;
                for(int x=slash-2;x<first-1;x++){
                    if((ink[x]&(1<<y))==0)continue;
                    if(Math.Abs(x-center)>2)return default;
                    hits++;
                }
                if(hits is <1 or >3)return default;
            }
            int used=wide?WideNumber(ink,begin):Number(ink,slash-5,scaled,out begin);
            if(used<0)return default;
            // A darker retry must not turn a faint leading 1 into whitespace
            // and silently convert a partially readable 110 to 10.
            if(threshold<125 && used<100)
                for(int x=begin-6;x<=begin-2;x++)
                    for(int y=0;y<16;y++)if(shades[x*16+y]<125)return default;
            for(int x=begin-4;x<=86;x++){
                int top=G(b,1040+x,210),bottom=G(b,1040+x,238);
                if(dim==0 ? top<190 || bottom<190 : Math.Abs(top-dim)>12 || Math.Abs(bottom-dim)>12)return default;
            }
            return (used,cap);
        }
    }
}
