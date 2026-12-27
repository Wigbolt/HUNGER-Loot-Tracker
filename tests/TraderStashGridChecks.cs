// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    static void CheckTraderStashGrid(){
        foreach(var (height,start,length,scroll) in new[]{
            (1440,174,289,0),(1440,197,289,98),(1440,1044,288,3776),
            (1600,507,368,1266),(1600,1124,368,3616),(1440,492,500,760),(1440,1035,296,3623)}){
            using var frame=new Bitmap(2560,height);
            using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.Black);
                g.FillRectangle(Brushes.White,1347,100,40,40);
                g.FillRectangle(Brushes.Gray,1355,111,25,18);
                g.FillRectangle(Brushes.Gray,2473,start,5,length);
                if(start==174)g.FillRectangle(Brushes.White,2473,760,5,12);
                for(int y=251-scroll;y<height-214;y+=152)
                    if(y>=174)for(int col=0;col<10;col++)
                        g.DrawRectangle(Pens.Gray,1301+112*col,y,105,105);
            }
            if(ReadStashGrid(frame)!=new ShopGrid(scroll,height-108))
                throw new Exception("Stash row alignment at "+scroll);
            using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,2468,start+50,16,30);
            if(!TraderStashTab(frame) || ReadStashGrid(frame)!=null)
                throw new Exception("Covered stash scroll thumb");
            using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,1347,100,40,40);
            if(TraderStashTab(frame))throw new Exception("Inactive stash");
        }
    }
}
