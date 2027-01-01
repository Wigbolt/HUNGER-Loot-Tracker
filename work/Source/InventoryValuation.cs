// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

internal static class InventoryValuation {
    internal static string FormatMoney(long amount)=>
        string.Format("{0}g {1:00}s {2:00}c",amount/10000,amount/100%100,amount%100);

    internal static int CoinValue(string name)=>name switch {
        "Gold Coin"=>10000, "Silver Coin"=>100, "Copper Coin"=>1, _=>0
    };

    internal static bool TryPrice(string text,out int price)=>
        int.TryParse(text,out price) && price>=0 && price<=10000000;

    internal static long Copper(int quantity,int price)=>(long)quantity*price;

    internal static bool TryLine(string name,string quantity,string unitPrice,
        out int count,out int price,out long value){
        count=price=0;
        value=0;
        if(string.IsNullOrWhiteSpace(name) || name=="Unknown" || name=="Select key..." ||
           !int.TryParse(quantity,out count) || count<1 || count>9999 ||
           !TryPrice(unitPrice,out price))return false;
        value=Copper(count,price);
        return true;
    }

    internal static int GainedUnits(int count,int baseline,int previous)=>
        count-Math.Max(0,baseline-previous);

    internal static bool TryPouch(string gold,string silver,string copper,out long balance){
        balance=0;
        if(!int.TryParse(gold,out int g) || g<0 || g>9999 ||
           !int.TryParse(silver,out int s) || s<0 || s>99 ||
           !int.TryParse(copper,out int c) || c<0 || c>99)return false;
        balance=(g*100+s)*100+c;
        return true;
    }

    internal static bool Estimated(bool gearPartial,bool cachedBox,bool cachedSling,bool ambiguous,
        bool full,bool lockboxVisible,bool slingVisible)=>
        gearPartial || cachedBox || cachedSling || ambiguous || (full && (!lockboxVisible || !slingVisible));
}
