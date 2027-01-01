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
        using var sample=new Bitmap(2560,1440);
        void Paint(int start,int y){
            using var g=Graphics.FromImage(sample);
            g.Clear(Color.Black);
            g.FillRectangle(Brushes.White,1347,100,40,40);
            g.FillRectangle(Brushes.Gray,1355,111,25,18);
            g.FillRectangle(Brushes.Gray,2473,start,5,289);
            for(;y<1226;y+=152)
                for(int col=0;col<10;col++)g.DrawRectangle(Pens.Gray,1301+112*col,y,105,105);
        }
        foreach(var (start,y,expected) in new[]{(174,252,0),(175,252,0),(174,253,-1),(176,252,-1)}){
            Paint(start,y);
            int actual=ReadStashGrid(sample)?.Scroll??-1;
            if(actual!=expected)throw new Exception($"Stash thumb {start}, row {y}: {actual} instead of {expected}");
        }
        // Capture the actual selection markers over seven rows of identical items.
        Paint(174,251);
        var slots=new TraderQuote[70];
        var page=new StashList(slots,new(),"");
        for(int i=0;i<slots.Length;i++){
            slots[i]=new("Stash",i+1,"Heavy Ammunition",1,240);
            page.Visible[i+1]=new(1301+112*(i%10),251+152*(i/10),106,106);
        }
        page=GroupStash(page);
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        using var panel=new TraderPanel();
        var view=new TraderView(new TraderShop("Louis",1,TimeSpan.FromMinutes(10),[]),[],[]){Stash=page};
        panel.Prepare(view,0,1,new TraderSnapshot(now,"Live","Louis",1,now.AddMinutes(10),page.Items,[]),null,null,null,now);
        using(var g=Graphics.FromImage(sample))panel.DrawMarkers(g);
        if(sample.GetPixel(1299,300).G<200 || sample.GetPixel(2307,1210).G<200)
            throw new Exception("Stash selection not drawn on first and last item");
        if(ReadStashGrid(sample)!=new ShopGrid(0,1332))
            throw new Exception("Captured stash selection changed the grid");
        Paint(174,1440);
        using(var g=Graphics.FromImage(sample))panel.DrawMarkers(g);
        if(ReadStashGrid(sample)!=null)throw new Exception("Markers alone created a stash grid");
    }
}
