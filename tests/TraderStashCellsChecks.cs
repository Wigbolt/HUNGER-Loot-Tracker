// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    static void CheckSplitStashTab(){
        var saved=(scale,viewLeft,cachedFrame,scanPixels);
        try{
            var size=new Size(2560,720);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var screen=new WideFrame(size,CaptureMode.Hub);
            screen.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            using var app=new Loot{preparedDisplay=size,wideFrame=screen};
            app.CaptureTrader(0,false,Point.Empty); // Allocate the normal pinned frame on a blank fixture.
            cachedFrame=app.traderFrame;
            scanPixels=app.traderPixels;
            var view=new TraderView(new("Eloise",3,TimeSpan.FromMinutes(5),[]),[],[]);
            using(var g=Graphics.FromImage(screen.Image)){
                g.Clear(Color.FromArgb(48,48,48));
                using var rim=new SolidBrush(Color.FromArgb(170,170,170));
                g.FillRectangle(rim,viewLeft-34+673,50,18,5);
                g.FillRectangle(rim,viewLeft-34+673,50,5,15);
            }
            if(app.ReadShopStash(view,0,false,false)!=null)throw new Exception("Uncorrected dim tab");
            foreach(bool full in new[]{false,true}){
                if(app.ReadShopStash(view,0,full,true)?.Stash==null ||
                   G(app.traderFrame,1367,105)!=dimGrid[170] || G(app.traderFrame,1367,114)!=dimGrid[48] ||
                   G(app.traderFrame,2475,250)!=dimGrid[48])
                    throw new Exception("Split stash tab, grid and scrollbar must use one dim correction");
            }
            if(app.ReadShopStash(view,0,false,false)!=null || app.InTraderStash)
                throw new Exception("Retained corrected tab after switching back to raw input");
            app.wideFrame=null;
        }finally{(scale,viewLeft,cachedFrame,scanPixels)=saved;}
    }
    static void CheckTraderStashCells(){
        CheckSplitStashTab();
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
