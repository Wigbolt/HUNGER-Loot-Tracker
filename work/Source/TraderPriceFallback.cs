// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
partial class Loot {
    // Retry an unreadable amount within this frame. Never blend different captures.
    static int? FallbackPrice(TraderPixels frame,int baseline,TraderPixels.Group[] groups,bool scaledOffer=false){
        if(frame.Tiny || scale>=1 || groups.Length is <1 or >3)return null;
        var price=TraderText.Instance.PriceAt(frame,baseline,groups,true);
        // Resampling can soften the regular font into the compact glyph shapes.
        // Retry the whole amount with the same confidence and ambiguity checks.
        if(price!=null || (!scaledOffer && (scale is <.5f or >.67f)))return price;
        price=TraderText.Compact.Value.PriceAt(frame,baseline,groups,true);
        if(price==null)price=TraderText.Instance.PriceAt(frame,baseline,groups,resampled:true);
        if(price!=null || !scaledOffer)return price;
        var lower=TraderText.Compact.Value.PriceAt(frame,baseline+1,groups,true);
        if(lower!=null && lower==TraderText.Compact.Value.PriceAt(frame,baseline+2,groups,true))return lower;
        // The narrow 1 can be only three columns across. Keep the currency
        // checks and require agreement between independent pixel alignments.
        int amount=0,prior=int.MaxValue;
        foreach(var g in groups){
            int length=g.Length;
            if(length==0 && g.Right-g.Left==2)length=1;
            if(g.Scale<=0 || g.Scale>=prior || length<1 || length>(g.Scale==10000?3:2))return null;
            int value=0;
            for(int i=0;i<length;i++){
                int x=g.Length==0?g.Left-2:g.DigitX(i);
                int seen=-1,votes=0;
                for(int dy=-1;dy<=0;dy++)
                    for(int dx=-1;dx<=1;dx++){
                        var a=frame.Shape(x+dx,baseline+dy,8,15,34);
                        int? regular=TraderText.Instance.Digit(a),compact=TraderText.Compact.Value.Digit(a);
                        if(regular!=null && compact!=null && regular!=compact)return null;
                        if((regular??compact) is not int d)continue;
                        if(seen>=0 && seen!=d)return null;
                        seen=d;votes++;
                    }
                if(votes<2 || i==0 && seen==0 || g.Length==0 && seen!=1)return null;
                value=value*10+seen;
            }
            amount+=value*g.Scale;
            prior=g.Scale;
        }
        return amount;
    }
}
