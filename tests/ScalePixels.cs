// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot
{
    public static int StackChecks()
    {
        Init();
        LoadDigits();
        CheckWorkerCounters();
        CheckStackCover();
        CheckCoveredDigits();
        CheckRealStacks(Environment.GetEnvironmentVariable("HB_STACK_FRAMES"));
        Console.WriteLine($"PASS stack checks {CheckScalePixels()}");
        CheckAmmoBadgeContrast();
        return 0;
    }

    // Hide the artwork, leaving only the slot rim and a legible counter.
    static void CheckCoveredDigits()
    {
        using var frame=new Bitmap(2560,1440);
        int kept=0,stale=0,missed=0;
        foreach(int cols in new[]{10,12}){
            int x=(cols==10?1116:107)+112*(cols-1),y=cols==10?731:224;
            using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.Black);
                for(int i=0;i<cols;i++)g.DrawRectangle(Pens.White,x-112*i,y,105,105);
            }
            var old=TestItem("Heavy Ammunition",cols,1);
            old.bounds=new Rectangle(x,y,106,106);
            var prior=new Reading{valid=true,full=cols==12,capacity=cols,slots={old}};
            void Draw(int n,int dx,int dy){
                using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,x+74,y+77,26,23);
                void Digit(int d,int right){
                    var points=glyphs[d];
                    int left=x+74+right+dx-points.Max(p=>p.X),top=y+80+dy-points.Min(p=>p.Y);
                    foreach(var p in points)frame.SetPixel(left+p.X,top+p.Y,Color.White);
                }
                Digit(n%10,24);
                if(n>=10)Digit(n/10,11);
                if(RaidAmount(frame,old.item,x+74,y+77)!=n)throw new Exception($"Fixture {n} at {dx},{dy}");
            }
            foreach(int n in new[]{4,7,14,15}){
                Draw(n,0,0);
                old.count=n;
                old.counter=StackFoot(frame,old.bounds);
                foreach(int m in new[]{4,7,14,15})
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                    Draw(m,dx,dy);
                    ReadPanel(frame,cols,out var current);
                    if(!current.valid || current.capacity!=cols || current.slots.Count!=0)
                        throw new Exception("Expected covered slot in intact grid");
                    RestoreCoveredStacks(frame,prior,current);
                    if(n!=m)stale+=current.slots.Count;
                    else if(current.slots.SingleOrDefault() is Entry e && e.slot==cols && e.item==old.item && e.count==n)kept++;
                    else missed++;
                }
            }
        }
        Console.WriteLine($"Covered counters: kept={kept} missed={missed} stale={stale}");
        if(missed!=0 || stale!=0)throw new Exception("Covered stack regression");
    }

    static void CheckWorkerCounters()
    {
        using var frame=new Bitmap(2560,1440);
        counters=new();
        try {
            CachePixels(frame);
            const int x=2560-26, y=1440-23;
            // Last legal crop. Change one digit, erase the ink, then restore it.
            foreach(int n in new[]{14,15,15,1,14}){
                for(int j=0;j<23;j++)Array.Clear(scanPixels,(y+j)*2560+x,26);
                if(n!=1)foreach(var p in glyphs[n])
                    scanPixels[(y+4+p.Y)*2560+x+4+p.X]=0x9f9f9f;
                if(CachedAmount(frame,x,y,false)!=n || ReadAmount(frame,x,y,false,158,default)!=n)
                    throw new Exception("Worker counter "+n);
            }
            if(System.Runtime.Intrinsics.X86.Avx2.IsSupported && counters.Count!=0)
                throw new Exception("Duplicate native stack cache");
            if(CachedAmount(frame,100,100,true)!=-1 || !counters.ContainsKey((100,100,true)))
                throw new Exception("Coin cache changed");
            CheckCoinMasks(frame);
        } finally {
            cachedFrame=null;
            scanPixels=null;
            counters=null;
        }
    }

    static void CheckCoinMasks(Bitmap frame)
    {
        const int x=2560-47,y=1440-29,start=y*2560+x;
        Span<uint> rows=stackalloc uint[58];
        var random=new Random(191);
        for(int j=0;j<29;j++)for(int i=0;i<47;i++)
            scanPixels[start+j*2560+i]=random.Next(0x1000000);
        CoinMask(scanPixels,start,rows);
        for(int j=0;j<29;j++)for(int i=0;i<47;i++)
            if(((rows[2*j+i/32]>>(i%32)&1)!=0)!=Ink(frame,x+i,y+j))
                throw new Exception($"Coin mask {i},{j}");

        for(int j=0;j<29;j++)Array.Clear(scanPixels,start+j*2560,47);
        foreach(var p in glyphs[101])scanPixels[start+(p.Y+2)*2560+4+p.X]=0xffffff;
        void Expect(int n){
            if(CachedAmount(frame,x,y,true)!=n || ReadAmount(frame,x,y,true,158,default)!=n)
                throw new Exception("Coin cache expected "+n);
        }
        foreach(var tag in new object[]{null,new Size(1920,1080),new Size(3840,2160)}){
            frame.Tag=tag;
            foreach(int shift in new[]{0,8,16}){
                scanPixels[^1]=0x9f9f9f^(1<<shift);
                Expect(1);
                scanPixels[^1]=0x9f9f9f;
                Expect(-1);
            }
            scanPixels[^1]=0;
            Expect(1);
        }
        // Reload the digit templates without changing the pixels.
        var one=glyphs[101];
        var zero=glyphs[100];
        try{
            glyphs[100]=one; glyphs[101]=zero;
            PrepareDigits();
            Expect(0);
        }finally{
            glyphs[100]=zero; glyphs[101]=one;
            PrepareDigits();
        }
        Expect(1);
    }

    static int CheckScalePixels()
    {
        int cases=0,unreadable=0;
        // V23, 5.5 s, slots 16 and 25. Compression erases ink from the narrow 1.
        foreach(uint[] mask in new uint[][] {
            [0xc0400,0x1f0700,0x180700,0x180600,0x180300,0x180300,0xc0300,0x60300,0x10180,0x8180,0x841c0,0xfc7c0,0x7c080],
            [0xc0400,0x1f0780,0x180700,0x180600,0x180200,0x180300,0xc0300,0x60300,0x10180,0x100,0x84180,0xfc7c0,0x7c180]
        }){
            using var tile=new Bitmap(26,23);
            void Expect(int n){
                int actual=Amount(tile,0,0,false);
                if(actual!=n)throw new Exception($"Thin counter expected {n}, got {actual}");
                cases++;
            }
            for(int y=0;y<mask.Length;y++)for(int x=14;x<26;x++)
                if((mask[y]&(1u<<x))!=0)tile.SetPixel(x,y+3,Color.White);
            Expect(2);
            for(int y=0;y<mask.Length;y++)for(int x=0;x<14;x++)
                if((mask[y]&(1u<<x))!=0)tile.SetPixel(x,y+3,Color.White);
            Expect(12);
            tile.SetPixel(6,7,Color.White); // Extra ink outside the template.
            Expect(2);
        }
        // Native Woodchips counter. A one-pixel change opens a three-column gap.
        string[] rows={
            ".....................####.",
            "....................###...",
            "..................###.....",
            ".......##........###......",
            ".....#####......###.......",
            "......###......#####......",
            "......###......##..##.....",
            "......###.....##....##....",
            "......##.....##.....##....",
            "......##.....##.....##....",
            ".....###.....##.....#.....",
            ".....##......##....##.....",
            ".....##......#.....##.....",
            "....###......#....##......",
            "....#####....##..##.......",
            "....###.......####........"
        };
        foreach(int expected in new[]{6,16}) {
            using var counter=new Bitmap(26,23);
            for(int y=0;y<rows.Length;y++)
                for(int x=expected==6?11:0;x<26;x++)
                    if(rows[y][x]=='#')counter.SetPixel(x,y,Color.White);
            int read=Amount(counter,0,0,false);
            if(read!=expected)throw new Exception($"Separated digits expected {expected}, got {read}");
            if(expected==6) {
                for(int y=3;y<16;y++)
                    for(int x=7;x<10;x++)counter.SetPixel(x,y,Color.White);
                if(Amount(counter,0,0,false)!=6)throw new Exception("Stray edge changed 6");
                cases++;
            }
            cases++;
        }
        // A stray glint or even a thick vertical edge must not turn a single 1 into 11.
        using(var tile=new Bitmap(26,23)) {
            foreach(var p in glyphs[1]) tile.SetPixel(14+p.X,4+p.Y,Color.White);
            for(int i=0;i<36;i++) {
                tile.SetPixel(2+i%3,4+i/3,Color.White);
                if(Amount(tile,0,0,false)!=1) throw new Exception("Stray prefix changed stack at "+i);
                cases++;
            }
        }
        // Render once and use production normalization across viewport aspect ratios.
        // Shift the samples to cover sub-pixel phases at non-integral display scales.
        var quantities=new[]{1,2,3,5,6,7,8,9,11,12,13,14,15,30};
        var displays=new[]{new Size(2560,1440),new Size(1920,1080),new Size(3840,2160),
            new Size(2304,1440),new Size(1920,1440),new Size(1920,1200),new Size(1600,900),
            new Size(1680,1050),new Size(1366,768),new Size(1280,720),new Size(1280,1024),
            new Size(3440,1440),new Size(3840,1080),new Size(5120,1440)};
        using(var sheet=new Bitmap(2560,1440)) {
            using(var g=Graphics.FromImage(sheet)) g.Clear(Color.FromArgb(30,26,22));
            for(int i=0;i<quantities.Length;i++)
                for(int phase=0;phase<8;phase++)
                    foreach(var p in glyphs[quantities[i]])
                        sheet.SetPixel(181+i*112+(quantities[i]<10?12:quantities[i]==30?2:4)+p.X+phase%2,
                            301+phase*113+4+p.Y,Color.White);
            foreach(var size in displays)
            using(var shot=new Bitmap(size.Width,size.Height)) {
                float ratio=DisplayScale(size);
                using(var g=Graphics.FromImage(shot))
                    Resample(g,sheet,new Rectangle(ViewLeft(size,ratio),0,(int)Math.Round(2560*ratio),(int)Math.Round(1440*ratio)));
                using(var normalized=size==sheet.Size?null:NormalizeShot(shot)) {
                    int misses=0;
                    for(int i=0;i<quantities.Length;i++)
                        for(int phase=0;phase<8;phase++) {
                            int actual=Amount(normalized??shot,181+i*112,301+phase*113,false);
                            if(actual<0) misses++;
                            else if(actual!=quantities[i])
                                throw new Exception(size+" phase "+phase+" expected "+quantities[i]+" got "+actual);
                            cases++;
                        }
                    int budget=ratio<=.5f?12:ratio<.6f?6:ratio<.65f?2:0;
                    if(misses>budget) throw new Exception(size+" unreadable stacks "+misses+" > "+budget);
                    unreadable+=misses;
                }
            }
        }
        Console.WriteLine("Stack probes: {0} unreadable, no wrong quantities",unreadable);
        return cases;
    }
}
