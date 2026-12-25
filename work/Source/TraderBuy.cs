// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

partial class Loot {
    // Compare the displayed amounts as-is. The badge may be capacity rather than quantity.
    readonly record struct BuyChange(int Previous,int Difference) {
        public double Percent=>100.0*Difference/Previous;
        public string Magnitude=>Math.Abs(Percent)<0.1 && Difference!=0?"<0.1%":$"{Math.Abs(Percent):0.#}%";
        public string Label=>Difference==0?"SAME PRICE":Difference>0?"SAVE "+Magnitude:"PAY "+Magnitude+" MORE";
        public string Row=>Difference==0?"Same":Magnitude+(Difference>0?" less":" more");

        public static BuyChange? Compare(TraderRates rates,TraderSnapshot visit,TraderQuote item){
            if(visit?.Restock is not DateTimeOffset end || end<=visit.Seen ||
                item is not {Section:"Stock",Name:not null,Copper:>0} ||
                rates?.Previous(visit,item) is not int previous || previous<=0)return null;
            return new(previous,previous-item.Copper.Value);
        }
    }
}
