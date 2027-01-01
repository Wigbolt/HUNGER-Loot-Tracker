// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    // All inputs are original captures. Run both capture paths on a fresh scanner
    // so old inventory pixels cannot mask a missing Items anchor.
    public static int CheckTallTraders(string root,string compactHenriette){
        Init();
        LoadDigits();
        string tall=Path.Combine(root,"32x9-review","Universal-04");
        void Check(string path,int width,int height,string name,int rank,int? seconds,
            int[] asks,int bids,int? first=null,int? pocket=null,int offset=0,bool allowMissingTime=false){
            using var original=new Bitmap(path);
            if(original.Size!=new Size(width,height))throw new Exception("Unexpected source size "+path);
            foreach(bool inventory in new[]{false,true}){
                using var app=new Loot();
                var size=original.Size;
                scale=DisplayScale(size);
                viewLeft=ViewLeft(size,scale);
                using var screen=new WideFrame(size,CaptureMode.Hub);
                screen.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
                using(var g=Graphics.FromImage(screen.Image))g.DrawImageUnscaled(original,0,0);
                app.preparedDisplay=size;
                app.wideFrame=screen;
                int origin=app.TraderAt(0)?0:viewLeft>0 && app.TraderAt(viewLeft)?viewLeft:-1;
                var v=origin<0?null:app.CaptureAlignedTrader(ref origin,inventory,Point.Empty);
                app.wideFrame=null;
                void Fail(string part)=>throw new Exception($"{path} inventory={inventory} {part}");
                if(name==null){
                    if(v!=null)Fail("false trader");
                    continue;
                }
                if(v?.Shop.Vendor!=name || v.Shop.Rank!=rank || origin!=0)Fail("shop");
                if(v.ScrollY==null || v.InventoryOffset!=offset)Fail("inventory anchor");
                if((!allowMissingTime || v.Shop.Remaining!=null) && v.Shop.Remaining?.TotalSeconds!=seconds)Fail("clock");
                if(!v.Rows.Select(q=>q.Copper??0).SequenceEqual(asks))Fail("stock");
                if(inventory && (v.Bids.Count(q=>q.Copper!=null)!=bids ||
                    first!=null && !v.Bids.Any(q=>q.Section=="Items" && q.Slot==1 && q.Copper==first) ||
                    pocket!=null && !v.Bids.Any(q=>q.Section=="Equipment" && q.Slot==4 && q.Copper==pocket)))
                    Fail("inventory prices");
            }
        }
        foreach(var (frame,seconds) in new[]{(19,104),(20,103),(21,103),(22,102),(23,102),(24,101)})
            Check(Path.Combine(tall,"full",$"f-{frame:000}.bmp"),1680,1050,"Henriette",1,seconds,
                [280,530,9295,275],2,6372,74400);
        // The last seconds digit is blurred during the transition from 21 to 20.
        // A missing value is safe here. A guess of 21 or 22 is not.
        Check(Path.Combine(tall,"full","f-065.bmp"),1680,1050,"Louis",4,2600,
            [1730,5389],2,6534,76291,allowMissingTime:true);
        Check(compactHenriette,2304,1440,"Henriette",1,2270,[1050,280],2,4340,70680);
        Check(Path.Combine(tall,"screen","f-000.png"),1920,1440,"Henriette",1,3546,[310,120,85,1050],2,4726,55180);
        Check(Path.Combine(root,"replay","test-63.bmp"),2560,1440,"Henriette",1,2369,[270,490,295,120],42);
        Check(Path.Combine(root,"32x9-review","Native-eloise-d31","Eloise.png"),2560,720,"Eloise",3,677,
            [108,54,23,2534,1238,824,3767,185],42,offset:606);
        Check(Path.Combine(tall,"full","f-000.bmp"),1680,1050,null,0,null,[],0);
        Check(Path.Combine(root,"native-1610","s-117.bmp"),2304,1440,null,0,null,[],0);
        Console.WriteLine("PASS 11 native shops, 2 negatives, short and full scans on separate instances");
        return 0;
    }
}
