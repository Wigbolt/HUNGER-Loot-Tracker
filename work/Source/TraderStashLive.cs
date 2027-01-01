// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;

partial class Loot {
    static TraderSnapshot StashSnapshot(TraderView view,DateTimeOffset now)=>
        Snapshot(view,now,"Live") with {Inventory=view.Stash.Items,InventorySeen=true};
    readonly StashMemory shopStash=new();
    Bitmap tallShop;
    string stashVendor;
    int stashRank;
    DateTimeOffset? stashRestock;
    bool InTraderStash=>stashVendor!=null;

    void LeaveTraderStash(){
        if(!InTraderStash)return;
        shopStash.Clear();
        stashVendor=null;
        stashRestock=null;
        nextTraderInventory=0;
        inventoryTitle=null;
    }

    // Only the active trader screen owns this list. It is never a full F8 scan.
    static StashList GroupStash(StashList page){
        var rows=page.Items.GroupBy(q=>(q.Name,q.Copper)).Select(group=>{
            var first=group.First();
            if(group.Count()==1)return first;
            // A badge on a bag is capacity. Only sum counts for stackable goods.
            var product=products.FirstOrDefault(p=>p.name==first.Name);
            int? total=product?.max==1 ? group.Count() :
                group.All(q=>q.Badge>0)?group.Sum(q=>q.Badge.Value):null;
            return first with {Badge=total};
        }).ToArray();
        return new(rows,page.Visible,page.Status){Slots=page.Items};
    }

    TraderView ReadShopStash(TraderView view,int origin,bool full,bool dim){
        int gap=preparedDisplay.Width-ViewWidth(scale);
        bool split=preparedDisplay==new Size(2560,720) || preparedDisplay==new Size(5120,2160);
        // Both captured wide layouts have a 1280 px gutter. Their right-hand
        // grid starts 34 physical pixels left of the centered viewport's grid.
        int dx=split?gap/2-34-origin:0;
        bool tall=preparedDisplay.Width*10==preparedDisplay.Height*16;
        void Read(Graphics g,int x,int y,int width,int height,int offset){
            // Re-read raw pixels for every dim crop, including the tab probe.
            // Never apply the LUT to the already corrected header or grid.
            if(dim)g.TranslateTransform(x,y);
            var raw=CaptureRegion(g,x,y,width,height,local:dim,origin:new Point(origin+offset,0),skipGrid:true,extended:tall);
            if(dim){BrightenTrader(g,raw,false);g.ResetTransform();}
        }
        if(split){
            // The gear and stash tabs follow the grid. The scrollbar hugs the display edge.
            using var g=Graphics.FromImage(traderFrame);
            Read(g,1260,80,150,80,dx);
        }
        if(!TraderStashTab(traderFrame)){
            LeaveTraderStash();
            return null;
        }
        var now=DateTimeOffset.Now;
        var shop=view.Shop;
        var end=now+shop.Remaining;
        if(stashVendor!=shop.Vendor || stashRank!=shop.Rank || stashRestock<=now ||
            end.HasValue && stashRestock.HasValue && (end.Value-stashRestock.Value).Duration()>TimeSpan.FromSeconds(5)){
            shopStash.Clear();
            stashRestock=null;
            stashVendor=shop.Vendor;
            stashRank=shop.Rank;
            traderJournal?.Leave();
            inventoryTitle=null;
        }
        stashRestock??=end;
        nextTraderInventory=0;
        lastInventoryOffset=dx;
        var frame=tall?tallShop:traderFrame;
        if(split || !full || tall){
            using var g=Graphics.FromImage(frame);
            if(split){
                Read(g,1240,0,1220,1440,dx);
                Read(g,2460,0,48,1440,gap-origin);
            }else if(!full)Read(g,1240,0,1320,frame.Height,0);
            else Read(g,1240,1440,1320,160,0);
        }
        var prior=cachedFrame;
        try{
            cachedFrame=frame;
            var grid=ReadStashGrid(frame);
            var cells=grid==null?[]:ReadStashCells(frame,grid,shop.Font);
            var page=GroupStash(shopStash.Observe(grid,cells));
            return view with {Stash=page,ScrollY=null,InventoryOffset=dx,Bids=[]};
        }finally{cachedFrame=prior;}
    }

    static readonly byte[] dimLetters=TraderLut(.50), dimGrid=TraderLut(.625);
    static byte[] TraderLut(double exponent)=>Enumerable.Range(0,256)
        .Select(i=>(byte)(255*Math.Pow(i/255d,exponent))).ToArray();

    // Work on the private crop only, before bilinear scaling blurs tiny price strokes.
    static unsafe void BrightenTrader(Graphics g,RawRegion raw,bool header){
        var tile=raw.Tile;
        var bits=tile.LockBits(new Rectangle(Point.Empty,tile.Size),ImageLockMode.ReadWrite,PixelFormat.Format32bppRgb);
        try{
            for(int y=0;y<tile.Height;y++){
                var lut=header&&y<160?dimLetters:dimGrid;
                var row=(byte*)bits.Scan0+y*bits.Stride;
                for(int x=0;x<tile.Width;x++,row+=4){
                    row[0]=lut[row[0]];
                    row[1]=lut[row[1]];
                    row[2]=lut[row[2]];
                }
            }
        }finally{tile.UnlockBits(bits);}
        Resample(g,tile,raw.Destination);
    }

    bool DarkTrader(Bitmap frame){
        if(preparedDisplay!=new Size(2560,720))return false;
        int black=0;
        for(int x=80;x<1080;x+=20)if(G(frame,x,240)<11)black++;
        return black>=40 && TraderHourglass(frame,232,272);
    }
}
