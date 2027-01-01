// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Text.Json;

internal sealed class SetupOptions {
    public bool QuestTracking {get;set;}=true;
    public bool QuestIcons {get;set;}=true;
    public bool StoryIcons {get;set;}=true;
    public bool DailyIcons {get;set;}=true;
    public bool WeeklyIcons {get;set;}=true;
    public bool MonthlyIcons {get;set;}=true;
    internal bool AnyQuestIcons=>QuestIcons && (StoryIcons || DailyIcons || WeeklyIcons || MonthlyIcons);
    internal bool ShowQuestKind(string kind)=>QuestIcons && (kind switch{
        "daily"=>DailyIcons,"weekly"=>WeeklyIcons,"monthly"=>MonthlyIcons,_=>StoryIcons
    });
    public bool QuestsIntroduced {get;set;}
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
        // File.Exists also returns false when access is denied.
        try{return ReadExisting(path);}
        catch(Exception e)when(e is FileNotFoundException or DirectoryNotFoundException){return new();}
    }
    internal static SetupOptions ReadExisting(string path){
        var value=UserData.ReadJson<SetupOptions>(path);
        if(value?.Hidden==null)throw new JsonException("Invalid hidden profession list");
        return value;
    }
    internal static void Save(string path,SetupOptions options)=>Save(path,options,null,null,null);
    internal static void Save(string path,SetupOptions options,string stylePath,string style,Action saveProfile,Action applied=null){
        if(options?.Hidden==null)throw new JsonException("Invalid hidden profession list");
        // A later save must not land between publication and rollback or HUD application.
        // Like RunSingle, use handle lifetime, so even a reentrant caller cannot enter.
        var key=System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant());
        string id=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(key));
        using var guard=new System.Threading.Mutex(false,@"Local\HungerLootTracker.Setup."+id,out bool first);
        if(!first)throw new IOException("Preferences are already being saved. Please try again.");
        string json=JsonSerializer.Serialize(options);
        void SaveOptions()=>WriteThen(path,json,saveProfile);
        if(style==null)SaveOptions();
        else WriteThen(stylePath,style,SaveOptions);
        applied?.Invoke();
    }

    // Keep the replaced file until the remaining writes succeed. This handles
    // save errors, not a process or power loss between separate file renames.
    static void WriteThen(string path,string content,Action remaining){
        if(remaining==null){UserData.Write(path,content);return;}
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        string staged=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        string backup=File.Exists(path)?staged+".bak":null;
        var stream=new FileStream(staged,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        try{
            using(stream)
            using(var writer=new StreamWriter(stream))writer.Write(content);
            if(backup==null)File.Move(staged,path);
            else File.Replace(staged,path,backup);
        }catch{
            Cleanup(staged);
            throw;
        }
        try{remaining();}
        catch(Exception save){
            try{
                if(backup==null)File.Delete(path);
                else File.Move(backup,path,true);
            }catch(Exception restore)when(restore is IOException or UnauthorizedAccessException){
                throw new IOException("Could not restore "+Path.GetFileName(path)+". "+
                    (backup==null?"Check the new file.":"Previous copy: "+Path.GetFileName(backup)),
                    new AggregateException(save,restore));
            }
            throw;
        }
        if(backup!=null)Cleanup(backup);

        static void Cleanup(string file){
            try{File.Delete(file);}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){
                System.Diagnostics.Trace.WriteLine("Temporary preferences cleanup failed ("+e.GetType().Name+")");
            }
        }
    }
}
