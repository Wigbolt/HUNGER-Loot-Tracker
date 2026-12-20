// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

partial class Loot {
    static Bitmap boundFrame;
    static int[] boundPixels;
    static void BindFrame(Bitmap frame,int[] pixels) {
        boundFrame=frame;
        boundPixels=pixels;
    }
    static unsafe Bitmap CreateCapture() {
        var pixels=GC.AllocateArray<int>(2560*1440,pinned:true);
        fixed(int* p=pixels){
            var frame=new Bitmap(2560,1440,2560*4,System.Drawing.Imaging.PixelFormat.Format32bppArgb,(IntPtr)p);
            BindFrame(frame,pixels);
            return frame;
        }
    }

    // Each lane belongs to a different template. Keep the scalar summation order.
    static class Batch {
        const int Block=64;
        static readonly int[] active;
        public static ReadOnlySpan<int> Active=>active;
        static readonly int[] squareOffsets,wideOffsets;
        public static ReadOnlySpan<int> Offsets(bool wide)=>wide?wideOffsets:squareOffsets;
        static int[] OffsetsFor(int width) => Array.ConvertAll(active,i=>
            (i/20*106/20+2)*2560+i%20*width/20+(width==218?4:2));
        static readonly float[] table;
        static readonly int[] indices;
        static readonly float[][] unique;
        [ThreadStatic] static float[] scores;
        public static readonly int Width;
        static Batch() {
            string mode=Environment.GetEnvironmentVariable("LOOT_LANES");
            Width=mode=="1"?1:Avx512F.IsSupported && mode!="8"?16:Avx.IsSupported?8:1;
            indices=new int[iconProducts.Length*3];
            var ids=new Dictionary<float[],int>(ReferenceEqualityComparer.Instance);
            var templates=new List<float[]>();
            for(int i=0;i<indices.Length;i++){
                var art=iconProducts[i/3].variants[i%3];
                if(!ids.TryGetValue(art,out int id)){
                    ids.Add(art,id=templates.Count);
                    templates.Add(art);
                }
                indices[i]=id;
            }
            unique=templates.ToArray();
            var mask=new List<int>();
            for(int i=0;i<400;i++){
                int x=i%20,y=i/20;
                if(x>=1 && x<=18 && y>=1 && y<=18 && ((x>=6 && x<=13)||(y>=6 && y<=13)))mask.Add(i);
            }
            active=mask.ToArray();
            squareOffsets=OffsetsFor(106);
            wideOffsets=OffsetsFor(218);
            int padded=(unique.Length+Block-1)/Block*Block;
            table=new float[padded*active.Length];
            for(int i=0;i<unique.Length;i++) {
                var f=unique[i];
                int offset=i/Block*Block*active.Length+i%Block;
                for(int k=0;k<active.Length;k++)table[offset+k*Block]=f[active[k]];
            }
        }
        public static float[] Evaluate(float[] a) {
            var output=scores??=new float[(indices.Length+Block-1)/Block*Block];
            if(Width==16) Wide(a,output);
            else if(Width==8) Narrow(a,output);
            else {
                for(int i=0;i<unique.Length;i++){
                    var f=unique[i];
                    float s=0;
                    for(int j=0;j<400;j++)s+=a[j]*f[j];
                    output[i]=s;
                }
            }
            // First-seen order guarantees indices[i] <= i. Expand backwards
            // to preserve every tie without overwriting an unread score.
            for(int i=indices.Length-1;i>=0;i--)output[i]=output[indices[i]];
            return output;
        }
        static unsafe void Wide(float[] input,float[] output){
            fixed(float* src=table, dst=output){
                float* p=src;
                for(int j=0;j<unique.Length;j+=Block){
                    var s0=Vector512<float>.Zero;
                    var s1=Vector512<float>.Zero;
                    var s2=Vector512<float>.Zero;
                    var s3=Vector512<float>.Zero;
                    foreach(int k in active){
                        var t=Vector512.Create(input[k]);
                        s0+=t*Vector512.Load(p+0);
                        s1+=t*Vector512.Load(p+16);
                        s2+=t*Vector512.Load(p+32);
                        s3+=t*Vector512.Load(p+48);
                        p+=Block;
                    }
                    s0.Store(dst+j+0);
                    s1.Store(dst+j+16);
                    s2.Store(dst+j+32);
                    s3.Store(dst+j+48);
                }
            }
        }
        static unsafe void Narrow(float[] input,float[] output){
            fixed(float* src=table, dst=output){
                float* p=src;
                for(int j=0;j<unique.Length;j+=Block){
                    var s0=Vector256<float>.Zero;
                    var s1=Vector256<float>.Zero;
                    var s2=Vector256<float>.Zero;
                    var s3=Vector256<float>.Zero;
                    var s4=Vector256<float>.Zero;
                    var s5=Vector256<float>.Zero;
                    var s6=Vector256<float>.Zero;
                    var s7=Vector256<float>.Zero;
                    foreach(int k in active){
                        var t=Vector256.Create(input[k]);
                        s0+=t*Vector256.Load(p+0);
                        s1+=t*Vector256.Load(p+8);
                        s2+=t*Vector256.Load(p+16);
                        s3+=t*Vector256.Load(p+24);
                        s4+=t*Vector256.Load(p+32);
                        s5+=t*Vector256.Load(p+40);
                        s6+=t*Vector256.Load(p+48);
                        s7+=t*Vector256.Load(p+56);
                        p+=Block;
                    }
                    s0.Store(dst+j+0);
                    s1.Store(dst+j+8);
                    s2.Store(dst+j+16);
                    s3.Store(dst+j+24);
                    s4.Store(dst+j+32);
                    s5.Store(dst+j+40);
                    s6.Store(dst+j+48);
                    s7.Store(dst+j+56);
                }
            }
        }
    }
}
