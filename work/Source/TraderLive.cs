// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot {
    // Hub-only preview. Trader data never enters the bag, raid or market pipelines.
    static readonly Rectangle TraderProbe=new(232,272,32,32);
    Bitmap traderProbeTile,traderFrame;
    int[] traderPixels;
    int lastInventoryOffset;
    TraderPanel traderPanel;
    bool traderVisited;
    long traderRetry;
    long lastTraderRead;
    int lastTraderOrigin;
    sealed record TraderRow(int Position,string Name,int? Quantity,int? Copper,bool Hovered,string Kind=null);
    // The family helps the player find a tooltip. Never use it as a product or quote.
    static string ShopKind(Product[] family){
        if(family==null)return null;
        if(Array.Exists(family,p=>p.name=="Lavender For Elodie"))return "Missive";
        if(Array.TrueForAll(family,p=>p.name.Contains(" Recipe - ")))return "Recipe";
        return Array.TrueForAll(family,p=>p.skin)?"Schema":null;
    }
    sealed record TraderView(TraderShop Shop,TraderRow[] Rows,TraderBid[] Bids=null,string Feedback=null,int? ScrollY=0,int InventoryOffset=0,int StockY=0,StashList Stash=null);
    sealed record TraderTitle(string Vendor,int Position,byte[] Ink,Task<string> Work);
    TraderTitle traderTitle,inventoryTitle;

    static bool TraderHourglass(Bitmap tile,int x,int y){
        int white=0,dark=0;
        for(int j=0;j<32;j+=2)
            for(int i=0;i<32;i+=2){
                int value=G(tile,x+i,y+j);
                if(value>140)white++;
                if(value<100)dark++;
            }
        return white>=24 && white<=112 && dark>=105;
    }

    // Native UHD may use either caption width. Cover both 32px probes in
    // one capture, with an even width for the 1.5x physical pixel grid.
    const int ShopShift=15;
    static Rectangle ShopProbe(Size display)=>display switch {
        {Width:5120,Height:2160}=>new(TraderProbe.X+ShopShift,272,32,32),
        {Width:3840,Height:2160}=>new(TraderProbe.X,272,48,32),
        _=>TraderProbe
    };

    bool TraderAt(int origin){
        var area=ShopProbe(preparedDisplay);
        var tile=traderProbeTile??=new Bitmap(48,32);
        using(var g=Graphics.FromImage(tile))
            CaptureRegion(g,area.X,area.Y,area.Width,area.Height,true,origin:new Point(origin,0));
        bool Hit(int x)=>TraderHourglass(tile,x,0) && (traderPanel?.Visible==true || TraderProbeShape(tile,x));
        return Hit(0) || (area.Width>TraderProbe.Width && Hit(ShopShift));
    }

    // At a narrow side margin both probe regions can contain the same hourglass.
    // A hit on the first probe alone does not determine the grid origin.
    TraderView CaptureAlignedTrader(ref int origin,bool inventory,Point? replayCursor=null){
        var view=CaptureTrader(origin,inventory,replayCursor);
        if(view!=null || origin!=0 || viewLeft<=0 || viewLeft>=TraderProbe.Width*scale ||
            traderPanel?.CoveredShop!=null || !TraderAt(viewLeft))return view;
        // Rounding a pair of narrow gutters can move the entire shop to the
        // right. Only retry an unreadable shop, never a recognized one.
        int limit=Math.Min(viewLeft+2,preparedDisplay.Width-ViewWidth(scale));
        for(int x=viewLeft;x<=limit;x++){
            if(x!=viewLeft && !TraderAt(x))continue;
            var other=CaptureTrader(x,inventory,replayCursor);
            if(other==null)continue;
            if(other.Shop.Remaining==null)return null;
            origin=x;
            return other;
        }
        return null;
    }

    TraderView CaptureTrader(int origin,bool inventory=false,Point? replayCursor=null){
        if(traderFrame==null){
            traderPixels=GC.AllocateArray<int>(2560*1600,pinned:true);
            unsafe {
                fixed(int* p=traderPixels){
                    traderFrame=new Bitmap(2560,1440,2560*4,PixelFormat.Format32bppArgb,(IntPtr)p);
                    tallShop=new Bitmap(2560,1600,2560*4,PixelFormat.Format32bppArgb,(IntPtr)p);
                }
            }
        }
        var frame=traderFrame;
        frame.Tag=scale==1?null:(object)preparedDisplay;
        // Capture the grid and the space to its right for tooltip titles, in one frame.
        RawRegion raw;
        using(var g=Graphics.FromImage(frame))
            raw=CaptureRegion(g,0,0,inventory?2560:1820,inventory?1440:720,true,origin:new Point(origin,0));
        tallShop.Tag=frame.Tag;
        bool dim=false;
        var pointer=replayCursor??Cursor.Position-new Size(origin,0);
        var cursor=GridPoint(pointer,scale);
        var previous=cachedFrame;
        var pixels=scanPixels;

        try{
            cachedFrame=frame;
            scanPixels=traderPixels;
            // Desktop capture includes Vizier. Never scan its list as game stock.
            if(traderPanel?.CoveredShop is TraderView covered){
                traderTitle=null;
                var header=AlignedShop(frame,0);
                if(header==null && DarkTrader(frame)){
                    using var g=Graphics.FromImage(frame);
                    BrightenTrader(g,raw,true);
                    header=AlignedShop(frame,0);
                    dim=true;
                }
                if(header==null||header.Vendor!=covered.Shop.Vendor||header.Rank!=covered.Shop.Rank||
                    header.Remaining is TimeSpan remaining&&covered.Shop.Remaining is TimeSpan prior&&
                    remaining>prior+TimeSpan.FromSeconds(5)||
                    traderJournal?.Display?.Restock is DateTimeOffset end&&
                    !SameTraderCycle(covered.Shop.Vendor,covered.Shop.Rank,end,header,DateTimeOffset.Now))return null;
                return LocateInventory(covered with {Shop=covered.Shop with {Remaining=header.Remaining}},false);
            }
            int rows=traderPanel is {Visible:true,TopY:<640}?1:2;
            var view=ReadTraderView(frame,cursor,ref traderTitle,rows);
            if(view==null && DarkTrader(frame)){
                using(var g=Graphics.FromImage(frame))BrightenTrader(g,raw,true);
                view=ReadTraderView(frame,cursor,ref traderTitle,rows);
                dim=true;
            }
            // A narrow apparent gutter may instead be a horizontally stretched shop.
            // Retry only the header of a recognized shop. Keep its stock untouched.
            int extra=preparedDisplay.Width-ViewWidth(scale);
            if(view?.Shop.Remaining==null && origin==0 && raw.Tile!=null && extra>0 && extra<TraderProbe.Width*scale &&
                (view?.Shop??AlignedShop(frame,0)) is TraderShop priorShop){
                using var g=Graphics.FromImage(frame);
                g.SetClip(new Rectangle(0,0,1240,320));
                var dest=raw.Destination;
                dest.Width=raw.Tile.Width*2560f/preparedDisplay.Width;
                Resample(g,raw.Tile,dest);
                // Require a direct timer read and agreement on the same captured header.
                var corrected=TraderText.Instance.Read(frame,0);
                if(corrected?.Remaining!=null && corrected.Vendor==priorShop.Vendor && corrected.Rank==priorShop.Rank &&
                    (priorShop.Remaining==null || priorShop.Remaining==corrected.Remaining)){
                    // Preserve recognized stock. Otherwise render the whole capture in
                    // one pass so tooltip text cannot cross a resampling seam.
                    if(view==null)g.ResetClip();
                    else g.SetClip(new Rectangle(1240,0,1320,inventory?1440:720));
                    Resample(g,raw.Tile,dest);
                    if(TraderScroll(frame) is int row && ItemsCentered(frame,row)){
                        var candidate=view==null?ReadTraderView(frame,cursor,ref traderTitle,rows):
                            view with {Shop=priorShop with {Remaining=corrected.Remaining}};
                        if(candidate!=null){
                            int dx=(int)Math.Round(1302*(preparedDisplay.Width/2560f-scale));
                            var aligned=LocateInventory(candidate,inventory,dx);
                            if(inventory){
                                CompleteAlignedBids(g,raw.Tile,aligned,row,dx);
                                Resample(g,raw.Tile,dest);
                            }
                            return aligned;
                        }
                    }
                    // A rejected alignment touched both panes. Restore the original
                    // capture before the ordinary inventory search uses it.
                    g.ResetClip();
                }
                Resample(g,raw.Tile,raw.Destination);
            }
            if(view==null)return null;
            return LocateInventory(view,inventory);

            TraderView LocateInventory(TraderView next,bool read,int offset=0){
                if(offset==0 && ReadShopStash(next,origin,inventory,dim) is TraderView stash)return stash;
                next=next with {Stash=null};
                int? shift=TraderScroll(frame);
                int span=preparedDisplay.Width-ViewWidth(scale)-origin;
                if(span>0 && (shift==null || !ItemsCentered(frame,shift.Value)))
                    (offset,shift)=FindTraderInventory(frame,origin,span,read,shift.HasValue);
                lastInventoryOffset=offset;
                var bagCursor=GridPoint(pointer-new Size(offset,0),scale);
                Product Recipe(int slot,Rectangle bounds,Product[] family)=>bounds.Contains(bagCursor)?
                    ReadTraderTitle(frame,bounds,next.Shop.Vendor,slot,family,ref inventoryTitle):null;
                return next with {InventoryOffset=offset,ScrollY=shift,Bids=!read?null:
                    shift is int dy?ReadTraderInventory(frame,dy,next.Shop.Font,Recipe):[]};
            }
        }finally{
            cachedFrame=previous;
            scanPixels=pixels;
        }
    }

    // A translated crop can preserve fine strokes lost in horizontal resampling.
    // Use the same raw frame, never another capture or a previous trader's values.
    void CompleteAlignedBids(Graphics g,Bitmap source,TraderView view,int row,int dx){
        var region=PhysicalBounds(new Rectangle(1240,0,1320,1440),scale,Point.Empty);
        if(!captureTiles.TryGetValue(region.Size,out var tile))
            captureTiles[region.Size]=tile=new Bitmap(region.Width,region.Height,PixelFormat.Format32bppRgb);
        using(var crop=Graphics.FromImage(tile)){
            crop.Clear(Color.Black);
            crop.DrawImageUnscaled(source,-region.X-dx,0);
        }
        Resample(g,tile,new RectangleF(region.X/scale,0,region.Width/scale,region.Height/scale));
        if(TraderScroll(traderFrame)!=row || !ItemsCentered(traderFrame,row))return;
        var other=ReadTraderInventory(traderFrame,row,view.Shop.Font);
        // Only fill missing fields on an independently identified item in the same slot.
        for(int i=0;i<view.Bids.Length;i++){
            var bid=view.Bids[i];
            if(bid.Name==null || bid.Copper!=null && bid.Badge!=null)continue;
            var match=Array.Find(other,q=>q.Section==bid.Section && q.Slot==bid.Slot && q.Name==bid.Name);
            if(match==null || bid.Copper!=null && match.Copper!=bid.Copper ||
                bid.Badge!=null && match.Badge!=null && match.Badge!=bid.Badge)continue;
            view.Bids[i]=bid with {Copper=bid.Copper??match.Copper,Badge=bid.Badge??match.Badge};
        }
    }

    // Keep the shop intact. Probe the last alignment first, then scan overlapping
    // strips of the right pane. Recheck the glyph after snapping to native pixels.
    (int Offset,int? Scroll) FindTraderInventory(Bitmap frame,int origin,int span,bool read,bool near){
        using var g=Graphics.FromImage(frame);
        void Capture(int dx,bool full,bool search=false)=>CaptureRegion(g,1240,0,full||search?1320:112,full?1440:720,
            origin:new Point(origin+dx,0),skipGrid:true);
        if(lastInventoryOffset!=0 && lastInventoryOffset>=-origin && lastInventoryOffset<=span){
            Capture(lastInventoryOffset,read);
            if(TraderScroll(frame) is int prior && ItemsCentered(frame,prior))return (lastInventoryOffset,prior);
        }
        // A centered view can place the printed glyph just left of the rounded
        // anchor. Check both edges on a small strip before recapturing the bag.
        if(near)for(int delta=1;delta<=Math.Min(2,origin);delta++){
            if(lastInventoryOffset==-delta)continue;
            Capture(-delta,false);
            if(TraderScroll(frame) is not int row || !ItemsCentered(frame,row))continue;
            if(read){
                Capture(-delta,true);
                if(TraderScroll(frame)!=row || !ItemsCentered(frame,row))continue;
            }
            return (-delta,row);
        }
        int step=Math.Max(1,(int)(1200*scale));
        for(int start=0;start<span;start+=step){
            Capture(start,false,true);
            if(ItemsColumn(frame) is not int x)continue;
            int dx=start+(int)Math.Round((x-1302)*scale);
            // Fractional scaling can round a strip and a slot to adjacent pixels.
            foreach(int candidate in new[]{dx,dx-1,dx+1}){
                if(candidate<0||candidate>span)continue;
                Capture(candidate,read);
                if(TraderScroll(frame) is int shift && ItemsCentered(frame,shift))return (candidate,shift);
            }
        }
        return (0,null);
    }

    bool traderRefreshUsed;
    bool TraderInventoryDue(Point bagPoint,long tick){
        if(traderPanel?.CoveredShop!=null)return false;
        bool due=tick>=nextTraderInventory ||
            traderJournal?.Display?.Inventory is TraderQuote[] items &&
            Array.Exists(items,q=>q.Section=="Items" && q.Name==null &&
                OverBid(q,bagPoint,traderPanel?.CurrentScroll??0));
        if(due)traderRefreshUsed=false;
        return due;
    }

    bool RefreshTraderInventory(TraderView header,int origin){
        if(traderRefreshUsed || header is not {Bids:null,ScrollY:int scroll} || origin!=lastTraderOrigin ||
            traderPanel?.CoveredShop!=null || traderJournal?.Display is not {Restock:DateTimeOffset end} prior ||
            !SameTraderCycle(prior.Vendor,prior.Rank,end,header.Shop,DateTimeOffset.Now))return false;
        bool appeared=!prior.InventorySeen && traderPanel?.CurrentScroll==null;
        if(!appeared && !traderJournal.InventoryTitleReady(scroll))return false;
        if(traderJournal.Saved==null)return false;
        // Allow one upgrade per regular read, even if Items vanishes during capture.
        traderRefreshUsed=true;
        return true;
    }

    bool TryTrader(){
        if(traderWindow!=gameWindow){
            ClearTrader();
            traderWindow=gameWindow;
        }
        var resume=traderBookmark;
        traderBookmark=null;
        if(Environment.TickCount64<traderRetry || gameWindow==IntPtr.Zero || GetForegroundWindow()!=gameWindow)return false;
        try{
            int origin=0;
            if(!TraderAt(0)){
                if(viewLeft!=0 && GetForegroundWindow()!=gameWindow)return false;
                if(viewLeft==0 || !TraderAt(viewLeft)){
                    missedTraderFrame=true;
                    return BridgeTrader(lastTraderOrigin,probeMissing:true);
                }
                origin=viewLeft;
            }
            if(GetForegroundWindow()!=gameWindow)return false;
            // Read a shared icon's title before a brief hover ends.
            var bagPoint=GridPoint(Cursor.Position-new Size(origin+lastInventoryOffset,0),scale);
            bool read=TraderInventoryDue(bagPoint,Environment.TickCount64);
            var view=CaptureAlignedTrader(ref origin,read);
            if(!read && RefreshTraderInventory(view,origin)){
                if(GetForegroundWindow()!=gameWindow)return false;
                // Discard the probe. Only this full frame may reach the journal.
                view=CaptureAlignedTrader(ref origin,true);
            }
            if(view==null)return BridgeTrader(origin);
            if(view.Stash==null && view.Shop.Remaining==null && BridgeTrader(origin,live:view))return true;
            if(GetForegroundWindow()!=gameWindow)return false;
            var prior=traderJournal?.Display;
            var priorSaved=traderJournal?.Saved;
            if(prior!=null && (origin!=lastTraderOrigin || prior.Vendor!=view.Shop.Vendor ||
                prior.Rank!=view.Shop.Rank || prior.Restock is DateTimeOffset end &&
                view.Shop.Remaining!=TimeSpan.Zero &&
                !SameTraderCycle(prior.Vendor,prior.Rank,end,view.Shop,DateTimeOffset.Now))){
                traderJournal.Leave();
                nextTraderInventory=0;
            }
            if(resume==null || Environment.TickCount64>resume.Deadline)resume=traderBuyBookmark;
            traderBuyBookmark=null;
            if(resume!=null && (origin!=lastTraderOrigin || Environment.TickCount64>resume.Deadline ||
                !SameTraderCycle(resume.Vendor,resume.Rank,resume.End,view.Shop,DateTimeOffset.Now)))resume=null;
            lastTraderRead=Environment.TickCount64;
            lastTraderOrigin=origin;
            var pointer=Cursor.Position-new Size(origin,0);
            if(view.InventoryOffset!=0 && pointer.X>=1240*scale)
                pointer.X=pointer.X<view.InventoryOffset+1240*scale?-1:pointer.X-view.InventoryOffset;
            view=view with {Feedback=TraderFeedback(view,GridPoint(pointer,scale))};
            if(view.Stash==null)CheckTraderOpening(view);
            if(view.Stash==null && view.Bids!=null && traderJournal.Saved is TraderSnapshot saved && !ReferenceEquals(saved,priorSaved) && !AtReset(saved)){
                Pilot.History=historicalQuotes;
                _=Pilot.Offer(saved);
            }
            traderPanel??=new TraderPanel(Path.Combine(Path.GetDirectoryName(positionFile),"TraderArrows.txt")){OpenOrders=name=>{
                if(!BuddyToolsBlocked&&setup.Market&&traderPanel.Visible)
                    OpenBook(null,new TradePanel(this,name,true));
            }};
            var list=view.Stash==null?traderJournal.Display:StashSnapshot(view,DateTimeOffset.Now);
            traderPanel.PresentReading(view,origin,scale,list,
                historicalQuotes.IsCompletedSuccessfully?historicalQuotes.Result:null,
                view.Stash!=null && preparedDisplay.Width*10==preparedDisplay.Height*16?tallShop:traderFrame,pilot?.Prices,setup.Market&&setup.BidHints?marketSnapshot??localBids.Value:null,resume?.Restore);
            traderVisited=true;
            sample.Path="trader";
            return true;
        }catch(Exception e){
            ClearTrader();
            traderRetry=Environment.TickCount64+5000;
            WriteLog("TRADER preview "+e.GetType().Name+" "+e.Message);
            return false;
        }
    }

    static Rectangle TraderSlot(int position,int dy=0)=>new(80+56*(position%20)-(position%2)*56,
        344+dy+152*(position/20),position%2==0?106:218,106);

    // The top and bottom rims are independent of text size and the icon. Measure
    // both against the outside gutter, sharing one translation across the rows.
    static int? StockOffset(Bitmap frame,TraderOffer[] offers){
        // Horizontal displacement can be the entry animation. Don't confirm a moving list.
        if(StockRims(frame,offers,false,out int rows) is not int y ||
            StockRims(frame,offers,true,out int sides) is not (>=-2 and <=2))return null;
        // A second image can halve contrast on just one axis.
        if(2*sides<rows || 2*rows<sides)return null;
        // Keep the nominal row for subpixel rounding of the two rims.
        return Math.Abs(y)<=1?0:y;
    }

    static int? StockRims(Bitmap frame,ReadOnlySpan<TraderOffer> offers,bool horizontal,out int peak){
        const int radius=8, pad=radius+3, taps=7;
        Span<int> top=stackalloc int[2*pad+1],bottom=stackalloc int[2*pad+1];
        top.Clear();
        bottom.Clear();
        foreach(var offer in offers){
            var box=TraderSlot(offer.Position);
            for(int i=1;i<=taps;i++){
                int x=box.Left+box.Width*i/(taps+1);
                int y=box.Top+box.Height*i/(taps+1);
                for(int k=0;k<top.Length;k++){
                    top[k]+=horizontal?G(frame,box.Left+k-pad,y):G(frame,x,box.Top+k-pad);
                    bottom[k]+=horizontal?G(frame,box.Right+k-pad,y):G(frame,x,box.Bottom+k-pad);
                }
            }
        }
        int samples=taps*offers.Length,shift=0,centered=0;
        peak=0;
        for(int d=-radius;d<=radius;d++){
            int k=pad+d;
            int a=top[k]+top[k+1]-top[k-2]-top[k-3];
            int b=bottom[k]+bottom[k-1]-bottom[k+1]-bottom[k+2];
            int strength=Math.Min(a,b)>=12*samples?a+b:0;
            if(d==0)centered=strength;
            if(strength>peak){peak=strength;shift=d;}
        }
        if(samples==0 || peak<60*samples)return null;
        // With only one price visible, the next slot's rim and a single
        // bright icon detail can outscore two continuous sides.
        if(horizontal && offers.Length==1 && Math.Abs(shift)>2 && centered>=60*samples){
            var box=TraderSlot(offers[0].Position);
            int Paired(int d){
                int count=0,l=box.Left+d,r=box.Right+d;
                for(int i=1;i<=taps;i++){
                    int y=box.Top+box.Height*i/(taps+1);
                    if(G(frame,l,y)+G(frame,l+1,y)-G(frame,l-2,y)-G(frame,l-3,y)>=12 &&
                       G(frame,r,y)+G(frame,r-1,y)-G(frame,r+1,y)-G(frame,r+2,y)>=12)count++;
                }
                return count;
            }
            if(Paired(shift)<=1 && Paired(0)>=5){peak=centered;return 0;}
        }
        if(horizontal)return shift;
        // Exclude a second, fainter pair of rims. An icon edge alone cannot vote.
        for(int d=-radius;d<=radius;d++){
            if(Math.Abs(d-shift)<4)continue;
            int k=pad+d;
            int edge=Math.Min(top[k]-top[k-1],bottom[k]-bottom[k+1]);
            if(edge>12*samples && edge*16>peak)return null;
        }
        return shift;
    }

    // Retry a displaced regular heading only after a normal miss. The hourglass
    // must have a unique pair of bright caps with dark gaps above, below and inside.
    static Point? CaptionShift(Bitmap frame){
        Point? found=null;
        for(int y=277-8;y<=277+8;y++)
            for(int x=243-8;x<=243+8;x++){
                if(G(frame,x,y)<165 || G(frame,x-1,y)>110 || G(frame,x+19,y)>110 ||
                   G(frame,x+9,y-1)>110 || G(frame,x+9,y+22)>110 ||
                   G(frame,x+9,y+4)>110 || G(frame,x+9,y+17)<145)continue;
                int bright=0;
                for(int i=0;i<19;i+=2)
                    if(G(frame,x+i,y)>165 && G(frame,x+i,y+21)>165)bright++;
                if(bright<9)continue;
                if(found.HasValue)return null;
                found=new Point(x-243,y-277);
            }
        return found;
    }

    static TraderShop AlignedShop(Bitmap frame,int rows){
        var original=ReadTraderShop(frame,rows);
        if(original!=null && (original.Remaining!=null || original.Font!=TraderFont.Regular))return original;
        if(frame==null || !ReferenceEquals(frame,cachedFrame) || ReferenceEquals(frame,boundFrame) ||
            CaptionShift(frame) is not Point delta || delta.IsEmpty)return original;
        if(original!=null)rows=0;
        TraderShop shop;
        // Never translate the inventory or modify captured pixels. Only the normal
        // text reader sees these aligned bands, and it must also validate the timer.
        bool movedPrices=false;
        var raw=scanPixels;
        var copy=System.Buffers.ArrayPool<int>.Shared.Rent(2560*640);
        void Band(int from,int to,int dx,int dy){
            for(int y=from;y<to;y++)
                Array.Copy(raw,(y+dy)*2560+16+dx,copy,y*2560+16,1200);
        }
        try{
            Band(110,220,0,0);
            Band(255,320,delta.X,delta.Y);
            if(rows>0)Band(440,640,0,0);
            scanPixels=copy;
            shop=TraderText.Instance.Read(frame,rows);
            if(shop==null){
                Band(110,220,delta.X,delta.Y);
                shop=TraderText.Instance.Read(frame,rows);
            }
            if(shop==null && rows>0 && delta.X==0){
                Band(440,640,0,delta.Y);
                shop=TraderText.Instance.Read(frame,rows);
                movedPrices=true;
            }
        }finally{
            scanPixels=raw;
            System.Buffers.ArrayPool<int>.Shared.Return(copy,clearArray:true);
        }
        if(shop?.Remaining==null)return original;
        if(original!=null)return original.Vendor==shop.Vendor && original.Rank==shop.Rank?
            original with {Remaining=shop.Remaining}:original;
        // A price-band retry also needs the same measured displacement in the stock.
        return !movedPrices || StockRims(frame,shop.Offers,false,out _)==delta.Y?shop:null;
    }

    // On entry the stock slides in from the left. A repeated animation frame
    // can otherwise satisfy the journal's two-reading confirmation by itself.
    static bool StockInMotion(Bitmap frame,TraderOffer[] offers,int dy){
        int shifted=0;
        foreach(var offer in offers){
            var box=TraderSlot(offer.Position,dy);
            int Contrast(int x){
                int sum=0;
                for(int y=box.Top+23;y<box.Top+82;y+=4)
                    sum+=Math.Max(0,2*G(frame,x,y)-G(frame,x-4,y)-G(frame,x+4,y));
                return sum;
            }
            if(Contrast(box.Left)>=15*24)continue;
            // A rounded grid may place this rim just inside the slot. The strong
            // edge to its left then belongs to the preceding item, not an animation.
            if(Contrast(box.Left+1)>=15*48 && Contrast(box.Left+2)>=15*48)continue;
            for(int dx=3;dx<=10;dx++){
                if(Contrast(box.Left-dx)<15*48)continue;
                shifted++;
                break;
            }
        }
        return shifted*2>offers.Length;
    }

    static TraderView ReadTraderView(Bitmap frame,Point cursor,ref TraderTitle title,int shopRows=2){
        var shop=AlignedShop(frame,shopRows);
        if(shop==null || shop.Offers.Length==0){title=null;return null;}
        if(StockOffset(frame,shop.Offers) is not int dy){title=null;return null;}
        if(StockInMotion(frame,shop.Offers,dy)){title=null;return null;}
        bool over=false;
        var rows=new TraderRow[shop.Offers.Length];
        int kept=0;
        for(int i=0;i<rows.Length;i++){
            var offer=shop.Offers[i];
            var slot=TraderSlot(offer.Position,dy);
            bool wide=slot.Width==218, hovered=slot.Contains(cursor);
            int x=slot.X,y=slot.Y;
            // A tooltip can supply both a stray price and text above it.
            // Require art and a local rim. Recheck faint resampled rims against the grid.
            if(!Filled(frame,x,y,slot.Width))continue;
            if(Edge(frame,x,y,slot.Width)<8 &&
               (StockRims(frame,shop.Offers.AsSpan(i,1),false,out _) is not int rim || Math.Abs(rim-dy)>2))continue;
            var features=IconFeatures(frame,x,y,wide);
            var scores=Batch.Evaluate(features);
            var item=Identify(frame,x,y,features,wide:wide,shop:true,scores:scores);
            if(item!=null && (item.name==KeyLabel || sharedArt.ContainsKey(item)))item=null;
            var family=item==null||hovered?SharedFromScores(scores):null;
            var kind=item==null?ShopKind(family):null;
            int? count=TraderQuantity(frame,x,y,wide);
            if(hovered){
                over=true;
                if(family==null && item==null){
                    // A bright hover can weaken the match. The shortlist may contain
                    // only one representative for dozens of identical icons.
                    family=CloseIconCandidates(scores);
                    if(family.Length>0 && sharedArt.TryGetValue(family[0],out var group))family=group;
                }
                if(family is {Length:>0}){
                    item=ReadTraderTitle(frame,slot,shop.Vendor,offer.Position,family,ref title)??item;
                }else title=null;
            }
            if(shop.Font==TraderFont.Tiny && item?.max>1)count=TinyStack(frame,slot.Right-32,y+77,item.max,count);
            else if(count==null && (scale<1 || scale>1 && item?.max<=1) && !hovered)
                count=ScaledTraderBadge(frame,slot.Right-32,y+77,item);
            rows[kept++]=new(offer.Position,item?.name,count,offer.Copper,hovered,kind);
        }
        if(!over)title=null;
        if(kept==0)return null;
        if(kept!=rows.Length){
            Array.Resize(ref rows,kept);
            shop=shop with {Offers=Array.ConvertAll(rows,r=>new TraderOffer(r.Position,r.Copper))};
        }
        return new(shop,rows,StockY:dy);
    }

    static Product ReadTraderTitle(Bitmap frame,Rectangle slot,string vendor,int position,Product[] family,ref TraderTitle title){
        var ink=TraderInk(frame,slot);
        if(ink==null)title=null;
        else if(title!=null && title.Vendor==vendor && title.Position==position && SameTitle(ink,title.Ink)){
            if(title.Work.IsCompletedSuccessfully)return ResolveTitle(family,title.Work.Result);
        }else if(title==null || title.Work.IsCompleted){
            bool retry=scale<1;
            title=new(vendor,position,ink,Task.Run(()=>RecognizeTitle(ink,family,retry)));
        }
        return null;
    }

    static byte[] TraderInk(Bitmap frame,Rectangle slot){
        var region=TitleRegion(slot);
        if(region.Right>frame.Width || region.Bottom>frame.Height)return null;
        using var tile=frame.Clone(region,PixelFormat.Format32bppArgb);
        return TitleInk(tile);
    }

    string pendingTrader;
    long traderOpened;
    bool waitingLogged;
    void CheckTraderOpening(TraderView view){
        if(traderJournal.Display?.InventorySeen==true){
            if(waitingLogged)WriteLog($"TRADER ready {view.Shop.Vendor} after {lastTraderRead-traderOpened}ms");
            pendingTrader=null;
            waitingLogged=false;
            return;
        }
        if(pendingTrader!=view.Shop.Vendor){
            pendingTrader=view.Shop.Vendor;
            traderOpened=lastTraderRead;
            waitingLogged=false;
        }
        if(waitingLogged || lastTraderRead-traderOpened<1500 || view.Bids==null)return;
        waitingLogged=true;
        WriteLog($"TRADER pending {pendingTrader} rank={view.Shop.Rank} timer={view.Shop.Remaining.HasValue} "+
            $"grid={view.ScrollY.HasValue} bids={view.Bids.Length} prices={Array.FindAll(view.Bids,q=>q.Copper>0).Length} "+
            $"stock={view.Rows.Length} reason={view.Feedback}");
    }

    void ClearTrader(bool allowResume=false){
        EndTraderFrame(allowResume);
        LeaveTraderStash();
        pendingTrader=null;
        waitingLogged=false;
        lastTraderRead=0;
        lastInventoryOffset=0;
        traderJournal?.Leave();
        nextTraderInventory=0;
        inventoryTitle=null;
        traderTitle=null;
        if(traderPanel?.Visible==true)traderPanel.Hide();
    }
    void CloseTrader(){
        StopHistoryLoad();
        pilot?.Dispose();
        pilot=null;
        traderPanel?.Dispose();
        traderProbeTile?.Dispose();
        traderFrame?.Dispose();
        tallShop?.Dispose();
        traderPixels=null;
    }
}
