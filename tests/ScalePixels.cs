// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot
{
    public static int StackChecks()
    {
        Init();
        LoadDigits();
        Console.WriteLine($"PASS stack checks {CheckScalePixels()}");
        return 0;
    }

    static int CheckScalePixels()
    {
        int cases=0,unreadable=0;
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
