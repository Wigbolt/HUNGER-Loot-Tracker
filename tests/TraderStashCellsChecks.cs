// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    static void CheckTraderStashCells(){
        using var frame=new Bitmap(2560,1600);
        // A wide slot consumes two columns. The adjacent square has all four
        // empty corner marks. An unframed dark cell proves neither state.
        const int x=1301,y=174;
        using(var g=Graphics.FromImage(frame)){
            g.Clear(Color.Black);
            g.DrawRectangle(Pens.White,x,y,217,105);
            g.DrawRectangle(Pens.White,x+224,y,105,105);
            foreach(int i in new[]{12,94})
                foreach(int j in new[]{12,93})
                    g.FillRectangle(Brushes.White,x+224+i-1,y+j-1,5,5);
        }
        var visible=ReadStashCells(frame,new(152+77,y+132),TraderFont.Regular);
        if(visible.Length!=9 || visible[0].Slot!=11 || visible[0].Bounds!=new Rectangle(x,y,218,106) ||
           visible[1].Slot!=13 || !visible[1].Empty || visible.Count(c=>c.Empty)!=1 ||
           visible.Any(c=>c.Bid!=null))throw new Exception("Stash width, blank or empty slot");
        if(ReadStashCells(frame,new(229,y+131),TraderFont.Regular).Length!=0 ||
           ReadStashCells(frame,new(230,y+132),TraderFont.Regular).Length!=0)
            throw new Exception("Clipped stash icon or price");
        var tall=ReadStashCells(frame,new(78,1500),TraderFont.Compact);
        if(tall.Length!=70 || tall[0].Slot!=11 || tall[^1].Slot!=80 || tall.Any(c=>c.Empty || c.Bid!=null))
            throw new Exception("Scrolled stash row identity");
    }
}
