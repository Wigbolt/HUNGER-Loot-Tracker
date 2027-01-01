// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot
{
    // Optional native XP fixture. Read the actual tiles without starting the live loop.
    static void CheckWideFarmResult(string path)
    {
        FixtureInput.GuardBenchmark();
        using var bitmap=new Bitmap(path);
        var size=bitmap.Size;
        if(size!=new Size(5120,2160))throw new Exception("Expected native 5120x2160 Farm extraction");
        var oldScale=scale;
        var oldLeft=viewLeft;
        using var app=new Loot();
        const CaptureMode mode=CaptureMode.Report|CaptureMode.Death|CaptureMode.Extraction;
        using var frame=new WideFrame(size,mode);
        try {
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            app.preparedDisplay=size;
            frame.Select(mode,[new Rectangle(Point.Empty,size)]);
            using(var g=Graphics.FromImage(frame.Image))g.DrawImageUnscaled(bitmap,0,0);
            app.wideFrame=frame;
            bool win=app.ReadDetail(ExtractionArea,IsExtractionScreen);
            bool failed=app.ReadDetail(ExtractionArea,FailedBanner)||app.ReadDetail(DeathArea,IsDeathScreen);
            using var tile=new Bitmap(TimeArea.Width,TimeArea.Height);
            int minutes=app.ReadRaidTile(TimeArea,tile,b=>ReadMinutes(b,false),-1);
            string map=app.ReadDetail(FooterArea,b=>FooterMap(b,false));
            int sizeRead=app.ReadDetail(PartyArea,ReadParty);
            if(!RaidDisplay(size)||!win||failed||minutes!=5||map!=Farm||sizeRead!=1)
                throw new Exception($"Wide XP enabled={RaidDisplay(size)} win={win} failed={failed} minutes={minutes} map={map??"unknown"} party={sizeRead}");
            foreach(var region in new[]{new Rectangle(0,0,222,24),new Rectangle(268,0,32,24),new Rectangle(300,0,18,24)}){
                int masked=app.ReadDetail(PartyArea,b=>{
                    using var copy=new Bitmap(b){Tag=b.Tag};
                    using(var g=Graphics.FromImage(copy))g.FillRectangle(Brushes.Black,region);
                    return ReadParty(copy);
                });
                if(masked!=0)throw new Exception($"Party accepted without {region}");
            }
            if(app.ReadDetail(FooterArea,b=>FooterMap(b,true))!=null)
                throw new Exception("Win map accepted as failed XP");
            string incomplete=app.ReadDetail(FooterArea,b=>{
                using var copy=new Bitmap(b){Tag=b.Tag};
                using(var g=Graphics.FromImage(copy))g.FillRectangle(Brushes.White,60,0,60,20);
                return FooterMap(copy,false);
            });
            if(incomplete!=null)throw new Exception("Partial map title accepted");
            Console.WriteLine("PASS 5120x2160 solo Farm extraction, 5 minutes");
        } finally {
            app.wideFrame=null;
            scale=oldScale;
            viewLeft=oldLeft;
        }
    }

    static void CheckMinuteReading()
    {
        if(Environment.GetEnvironmentVariable("HUNGER_WIDE_FARM_XP") is string path)CheckWideFarmResult(path);
        // A 5120x1440 recording has R=74..76 across the failed XP footer.
        using(var banner=new Bitmap(ExtractionArea.Width,ExtractionArea.Height)){
            using var g=Graphics.FromImage(banner);
            g.Clear(Color.FromArgb(75,13,20));
            if(FailedBanner(banner))throw new Exception("Red footer without failed text");
            for(int i=0;i<125*5;i++)
                if((failedLetters[i>>3]&(1<<(i&7)))!=0)
                    banner.SetPixel(21+3*(i%125),37+3*(i/125),Color.White);
            void Stripe(int red,int green,int blue,int hits,bool expected){
                for(int i=0;i<12;i++)
                    banner.SetPixel(20+40*i,18,i<hits?Color.FromArgb(red,green,blue):Color.Black);
                if(FailedBanner(banner)!=expected || IsExtractionScreen(banner))
                    throw new Exception($"Failed XP banner R={red} G={green} B={blue} hits={hits}");
            }
            Stripe(74,12,19,12,true);
            Stripe(75,13,20,10,true);
            Stripe(125,22,32,12,true);
            Stripe(75,13,20,9,false);
            Stripe(75,50,52,12,false);
            Stripe(50,5,5,12,false);
            Console.WriteLine("PASS dim failed XP banner, contrast, text and coverage");
        }
        // Independent, upright glyphs at footer scale. Low bit is leftmost.
        int[] one={24,31,12,12,12,12,12,12,28,63};
        int[] eight={12,26,51,51,51,30,12,30,63,51,51,51,51,30};
        foreach(bool death in new[]{true,false})
        using(var tile=new Bitmap(TimeArea.Width,TimeArea.Height)) {
            Color paper=death?Color.Maroon:Color.Khaki;
            Color ink=death?Color.White:Color.Black;
            Action<int,int,int[]> glyph=delegate(int left,int top,int[] rows) {
                for(int y=0;y<rows.Length;y++)
                    for(int x=0;x<8;x++)
                        if((rows[y] & (1<<x))!=0) tile.SetPixel(left+x,top+y,ink);
            };
            foreach(bool two in new[]{false,true}) {
                int glass=two?17:31;
                using(var g=Graphics.FromImage(tile))
                using(var pen=new Pen(ink,2)) {
                    g.Clear(paper);
                    g.DrawLine(pen,glass,9,glass+17,9);
                    g.DrawLine(pen,glass,29,glass+17,29);
                    g.DrawLine(pen,glass+2,9,glass+15,29);
                    g.DrawLine(pen,glass+15,9,glass+2,29);
                }
                glyph(glass+31,13,one);
                if(two) glyph(61,9,eight);
                if(ReadMinutes(tile,death)!=-1) throw new Exception("Accepted missing minute suffix");
                using(var g=Graphics.FromImage(tile))
                using(var pen=new Pen(ink,2))
                    g.DrawLines(pen,new[]{new Point(73,23),new Point(73,13),new Point(81,22),
                        new Point(90,13),new Point(90,23)});
                if(ReadMinutes(tile,death)!=(two?18:1) || ReadMinutes(tile,!death)!=-1)
                    throw new Exception("Incorrect duration or banner polarity");
                using(var g=Graphics.FromImage(tile))
                using(var brush=new SolidBrush(paper))
                    g.FillRectangle(brush,glass+31,8,7,18);
                if(ReadMinutes(tile,death)!=-1) throw new Exception("Accepted missing leading digit");
            }
        }
        Console.WriteLine("PASS one and two minute digits, banner polarity and incomplete durations");
    }
}
