// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Text.Json;

internal sealed class SetupOptions {
    public bool IndividualPrices {get;set;}
    public bool InventoryPrices {get;set;}=true;
    public bool InventoryPricesIntroduced {get;set;}
    internal SetupOptions Copy()=>(SetupOptions)MemberwiseClone();
    public int InventoryPriceSize {get;set;}=1;
    public int InventoryPriceStyle {get;set;}=6;
    public bool ContainerPrices {get;set;}=true;
    public bool Gains {get;set;}=true;
    public bool Hover {get;set;}=true;
    public bool WishlistMarks {get;set;}=true;
    public bool Shortcuts {get;set;}=true;
    public bool Market {get;set;}=true;
    public bool MyStash {get;set;}=true;
    public bool TradeKey {get;set;}=true;
    public bool BidHints {get;set;}=true;
    public bool? AutoStart {get;set;}
    public bool? AutoEnd {get;set;}
    public bool? MatchAlerts {get;set;}
    public bool? RecipeKey {get;set;}
    [System.Text.Json.Serialization.JsonIgnore]
    public bool BookEnabled=>RecipeKey??Recipes;
    public bool Recipes {get;set;}=true;
    public bool Sound {get;set;}=true;
    public string[] Hidden {get;set;}=Array.Empty<string>();
    public string Seen {get;set;}="";
}

internal static class SetupStore {
    internal static SetupOptions Load(string path){
        if(!File.Exists(path))return new SetupOptions();
        var value=UserData.ReadJson<SetupOptions>(path);
        if(value?.Hidden==null)throw new JsonException("Invalid hidden profession list");
        return value;
    }
    internal static void Save(string path,SetupOptions options){
        if(options?.Hidden==null)throw new JsonException("Invalid hidden profession list");
        UserData.SaveJson(path,options);
    }
}
