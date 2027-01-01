// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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
        static readonly int tableStart;
        static readonly int[] indices;
        static readonly float[][] unique;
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
            // Keep each 64-byte SIMD load inside one cache line. The pinned array
            // owns the padding, so the offset stays valid across collections.
            table=GC.AllocateArray<float>(padded*active.Length+15,pinned:true);
            unsafe {
                fixed(float* p=table)tableStart=(int)((64-((nuint)p & 63)) & 63)/sizeof(float);
            }
            for(int i=0;i<unique.Length;i++) {
                var f=unique[i];
                int offset=tableStart+i/Block*Block*active.Length+i%Block;
                for(int k=0;k<active.Length;k++)table[offset+k*Block]=f[active[k]];
            }
        }
        // Cache only the pure template projection. Rims, stack counts and
        // tooltip evidence are still evaluated on every frame. A hash hit
        // alone is never sufficient, including for nearly identical keys.
        [ThreadStatic] static (float[] input,float[] result)[] recent;
        public static float[] Evaluate(float[] a) {
            recent??=new (float[],float[])[64];
            var bits=System.Runtime.InteropServices.MemoryMarshal.Cast<float,uint>(a.AsSpan());
            uint h=bits[149]*2654435761u ^ bits[212]*2246822519u ^ bits[248];
            int first=(int)(h>>27)*2;
            for(int i=first;i<first+2;i++){
                var saved=recent[i];
                if(saved.input!=null && bits.SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<float,uint>(saved.input.AsSpan())))
                    return saved.result;
            }
            // Evict the older sample, keeping memory bounded per worker.
            (recent[first],recent[first+1])=(recent[first+1],recent[first]);
            ref var slot=ref recent[first];
            slot.input??=new float[a.Length];
            slot.result??=ResultBuffer();
            Compute(a,slot.result);
            a.CopyTo(slot.input,0);
            return slot.result;
        }
        static void Compute(float[] a,float[] output){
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

        }
        // Reuse each template load across a group of independent stash slots.
        // Each dot product still visits the active pixels in the original order.
        public static float[] ResultBuffer()=>new float[(indices.Length+Block-1)/Block*Block];
        public static void Project(float[][] inputs,float[][] results,int count){
            int i=0;
            if(Width==16)for(;i+4<=count;i+=4)Four(inputs,results,i);
            if(Width==8)for(;i+2<=count;i+=2)Two(inputs,results,i);
            for(int j=0;j<i;j++){
                var output=results[j];
                for(int k=indices.Length-1;k>=0;k--)output[k]=output[indices[k]];
            }
            for(;i<count;i++)Compute(inputs[i],results[i]);
        }
        static unsafe void Four(float[][] inputs,float[][] results,int i){
            var a0=inputs[i+0];
            var a1=inputs[i+1];
            var a2=inputs[i+2];
            var a3=inputs[i+3];
            fixed(float* src=table){
                float* p=src+tableStart;
                for(int j=0;j<unique.Length;j+=Block){
                    Vector512<float> s00=default,s01=default,s02=default,s03=default;
                    Vector512<float> s10=default,s11=default,s12=default,s13=default;
                    Vector512<float> s20=default,s21=default,s22=default,s23=default;
                    Vector512<float> s30=default,s31=default,s32=default,s33=default;
                    foreach(int k in active){
                        var t0=Vector512.Create(a0[k]);
                        var t1=Vector512.Create(a1[k]);
                        var t2=Vector512.Create(a2[k]);
                        var t3=Vector512.Create(a3[k]);
                        var w0=Vector512.Load(p+0);
                        s00+=t0*w0; s10+=t1*w0; s20+=t2*w0; s30+=t3*w0;
                        var w1=Vector512.Load(p+16);
                        s01+=t0*w1; s11+=t1*w1; s21+=t2*w1; s31+=t3*w1;
                        var w2=Vector512.Load(p+32);
                        s02+=t0*w2; s12+=t1*w2; s22+=t2*w2; s32+=t3*w2;
                        var w3=Vector512.Load(p+48);
                        s03+=t0*w3; s13+=t1*w3; s23+=t2*w3; s33+=t3*w3;
                        p+=Block;
                    }
                    ref float d0=ref results[i+0][j];
                    s00.StoreUnsafe(ref d0,0);
                    s01.StoreUnsafe(ref d0,16);
                    s02.StoreUnsafe(ref d0,32);
                    s03.StoreUnsafe(ref d0,48);
                    ref float d1=ref results[i+1][j];
                    s10.StoreUnsafe(ref d1,0);
                    s11.StoreUnsafe(ref d1,16);
                    s12.StoreUnsafe(ref d1,32);
                    s13.StoreUnsafe(ref d1,48);
                    ref float d2=ref results[i+2][j];
                    s20.StoreUnsafe(ref d2,0);
                    s21.StoreUnsafe(ref d2,16);
                    s22.StoreUnsafe(ref d2,32);
                    s23.StoreUnsafe(ref d2,48);
                    ref float d3=ref results[i+3][j];
                    s30.StoreUnsafe(ref d3,0);
                    s31.StoreUnsafe(ref d3,16);
                    s32.StoreUnsafe(ref d3,32);
                    s33.StoreUnsafe(ref d3,48);
                }
            }
        }
        static unsafe void Two(float[][] inputs,float[][] results,int i){
            var a0=inputs[i+0];
            var a1=inputs[i+1];
            fixed(float* src=table){
                float* p=src+tableStart;
                for(int j=0;j<unique.Length;j+=Block){
                    Vector256<float> s00=default,s01=default,s02=default,s03=default,s04=default,s05=default,s06=default,s07=default;
                    Vector256<float> s10=default,s11=default,s12=default,s13=default,s14=default,s15=default,s16=default,s17=default;
                    foreach(int k in active){
                        var t0=Vector256.Create(a0[k]);
                        var t1=Vector256.Create(a1[k]);
                        var w0=Vector256.Load(p+0);
                        s00+=t0*w0; s10+=t1*w0;
                        var w1=Vector256.Load(p+8);
                        s01+=t0*w1; s11+=t1*w1;
                        var w2=Vector256.Load(p+16);
                        s02+=t0*w2; s12+=t1*w2;
                        var w3=Vector256.Load(p+24);
                        s03+=t0*w3; s13+=t1*w3;
                        var w4=Vector256.Load(p+32);
                        s04+=t0*w4; s14+=t1*w4;
                        var w5=Vector256.Load(p+40);
                        s05+=t0*w5; s15+=t1*w5;
                        var w6=Vector256.Load(p+48);
                        s06+=t0*w6; s16+=t1*w6;
                        var w7=Vector256.Load(p+56);
                        s07+=t0*w7; s17+=t1*w7;
                        p+=Block;
                    }
                    ref float d0=ref results[i+0][j];
                    s00.StoreUnsafe(ref d0,0);
                    s01.StoreUnsafe(ref d0,8);
                    s02.StoreUnsafe(ref d0,16);
                    s03.StoreUnsafe(ref d0,24);
                    s04.StoreUnsafe(ref d0,32);
                    s05.StoreUnsafe(ref d0,40);
                    s06.StoreUnsafe(ref d0,48);
                    s07.StoreUnsafe(ref d0,56);
                    ref float d1=ref results[i+1][j];
                    s10.StoreUnsafe(ref d1,0);
                    s11.StoreUnsafe(ref d1,8);
                    s12.StoreUnsafe(ref d1,16);
                    s13.StoreUnsafe(ref d1,24);
                    s14.StoreUnsafe(ref d1,32);
                    s15.StoreUnsafe(ref d1,40);
                    s16.StoreUnsafe(ref d1,48);
                    s17.StoreUnsafe(ref d1,56);
                }
            }
        }
        static unsafe void Wide(float[] input,float[] output){
            fixed(float* src=table, dst=output){
                float* p=src+tableStart;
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
                float* p=src+tableStart;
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
