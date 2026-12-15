// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;

partial class Loot
{
    static void CheckMinuteReading()
    {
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
