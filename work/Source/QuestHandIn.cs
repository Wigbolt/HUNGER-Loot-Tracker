// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;
using System.Linq;

partial class Loot {
    // At 1440p the hand-in column is marked by a red knot. Do not copy the
    // reward grid on ordinary frames, or rely on text in a specific locale.
    static bool HandInMark(Bitmap b,int x=0,int y=0){
        int hits=0;
        for(int i=0;i<28;i++)for(int j=0;j<28;j++){
            var c=b.GetPixel(x+i,y+j);
            if(c.R>=124 && c.R-c.G>=48 && c.R-c.B>=40)hits++;
        }
        return hits>=36 && hits<450;
    }
    static string HandInId(Bitmap b){
        if(!HandInMark(b,1367,195))return null;
        // Require the two illuminated dividers around the completion banner.
        foreach(int y in new[]{13,115}){
            int gold=0;
            for(int x=1000;x<1320;x+=8)
                if(b.GetPixel(x,y).G>155 && b.GetPixel(x,y+9).G<155)gold++;
            if(gold<24)return null;
        }
        using var snapshot=new HoverPixels(b);
        (string name,int count) Slot(int x){
            var product=Match(b,x,244);
            return product==null?default:(product.name,product.max==1?1:HoverAmount(b,x+74,321));
        }
        // Only accept an unambiguous full match of two rewards, the payment
        // and the sole requested stack. Other layouts still sync via J.
        var first=Slot(48);var second=Slot(160);var money=Slot(272);var given=Slot(1381);
        if(money.name!="Copper Coin" || money.count<=0 || given.name==null || given.count<=0)return null;
        var ids=questDefinitions.Value.Where(q=>q.Items.Count==1 && q.Items.TryGetValue(given.name,out int n) &&
            n==given.count && guides.TryGetValue(q.Id,out var guide) && guide.Copper==money.count &&
            guide.Prizes.Length==2 && (guide.Prizes[0].Item,guide.Prizes[0].Count)==first &&
            (guide.Prizes[1].Item,guide.Prizes[1].Count)==second).Take(2).ToArray();
        return ids.Length==1?ids[0].Id:null;
    }
}
