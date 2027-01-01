// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;

partial class Loot {
    const string CharacterFixtureRoot="HB_TEST_CHARACTER_ROOT";
    const string CharacterFixtureHero="HB_TEST_CHARACTER_HERO";
    const string CharacterFixtureValue="HB_TEST_CHARACTER_VALUE";
    const string CharacterRelay="--character-profile-relay";
    const string CharacterFixtureRaid="Run-20261228-aaaa";

    static void CheckProfile(bool condition,string message){
        if(!condition)throw new Exception(message);
    }

    static void CheckWrongCharacterRejected(string root){
        try { CharacterProfiles.Load(root); }
        catch(Exception e) when(e is IOException or InvalidDataException or JsonException){return;}
        throw new Exception("Invalid character file silently selected a profile.");
    }

    public static void CheckCharacterProfiles(){
        var fixture=Directory.CreateTempSubdirectory("hb-character-profile-");
        try {
            string root=fixture.FullName;
            string registry=Path.Combine(root,"characters.json");
            var original=CharacterProfiles.Load(root);
            CheckProfile(original.DataRoot==root && original.Active==null && original.Profiles.Count==0 &&
                !File.Exists(registry),"Legacy data should remain unassigned on first launch.");
            SaveCharacterFixture(root,7,"Second",2);
            string prefs=Path.Combine(root,"quick-setup.json");
            SetupStore.Save(prefs,new SetupOptions {Sound=false});
            UserData.Write(Path.Combine(root,"TraderCommunity","participation.txt"),"0");

            var first=original.Save(original.Add("Hugo"));
            CheckProfile(first.Active is {Id:CharacterProfiles.LegacyId,Name:"Hugo"} && first.DataRoot==root,
                "The first hero did not claim legacy data in place.");
            try { first.Add("Hugo");throw new Exception("A used hero accepted a second slot."); }
            catch(InvalidOperationException){}
            try { first.Add("Main");throw new Exception("An unknown hero accepted a slot."); }
            catch(ArgumentException){}
            string initialRegistry=File.ReadAllText(registry);
            File.Delete(registry);
            CheckWrongCharacterRejected(root);
            UserData.Write(registry,initialRegistry);
            using(var locked=File.Open(prefs,FileMode.Open,FileAccess.Read,FileShare.None))
                RestartFixture(root,"add","Eva","Eva",-1);
            CheckProfile(File.ReadAllText(registry)==initialRegistry,"Locked preferences changed the selected hero.");

            RestartFixture(root,"add","Eva","Eva",0);
            var alternate=CharacterProfiles.Load(root);
            string alternateRoot=alternate.DataRoot;
            CheckProfile(alternate.Active.Name=="Eva" && alternateRoot!=root &&
                alternate.Profiles.Select(p=>p.Name).SequenceEqual(new[]{"Hugo","Eva"}),"Hero order changed.");
            SaveCharacterFixture(alternateRoot,11,"Main",4);
            string moved=alternateRoot+"-backup";
            Directory.Move(alternateRoot,moved);
            CheckWrongCharacterRejected(root);
            CheckProfile(!Directory.Exists(alternateRoot),"Startup recreated a missing active character.");
            Directory.Move(moved,alternateRoot);
            RestartFixture(root,"select","Hugo","Hugo",7);
            Directory.Move(alternateRoot,moved);
            string beforeSwitch=File.ReadAllText(registry);
            RestartFixture(root,"select","Eva","Eva",-1);
            CheckProfile(!Directory.Exists(alternateRoot) && File.ReadAllText(registry)==beforeSwitch,
                "A missing switch target was recreated or selected.");
            Directory.Move(moved,alternateRoot);
            RestartFixture(root,"add","Serine","Serine",0);
            RestartFixture(root,"select","Eva","Eva",11);
            RestartFixture(root,"remove","Eva","Hugo",7);
            var current=CharacterProfiles.Load(root);
            var removed=current.Save(current.Remove("Serine"));
            CheckProfile(removed.Active==current.Active && removed.Profiles.Single().Name=="Hugo",
                "Deleting an inactive hero changed the current selection.");
            RestartFixture(root,"remove","Hugo","",0);
            var vacant=CharacterProfiles.Load(root);
            CheckProfile(vacant.Active==null && vacant.DataRoot!=root && vacant.DataRoot!=alternateRoot &&
                vacant.Profiles.Count==0 && !File.Exists(Path.Combine(vacant.DataRoot,"general-storage.json")),
                "Deleting the last hero did not create an empty unassigned data root.");
            CheckProfile(UserData.ReadJson<Storage>(Path.Combine(root,"general-storage.json")).Vendor==7 &&
                UserData.ReadJson<Storage>(Path.Combine(alternateRoot,"general-storage.json")).Vendor==11,
                "Deleting a legacy or alternate hero destroyed its archive.");
            var fresh=vacant.Save(vacant.Add("Eva"));
            CheckProfile(fresh.Active.Name=="Eva" && fresh.ActiveId==vacant.ActiveId &&
                fresh.ActiveId!=alternate.ActiveId && !File.Exists(Path.Combine(fresh.DataRoot,"general-storage.json")),
                "Adding a deleted hero reattached retired data or changed the empty root.");

            string saved=File.ReadAllText(registry);
            using(var locked=File.Open(registry,FileMode.Open,FileAccess.Read,FileShare.None))
                CheckWrongCharacterRejected(root);
            UserData.Write(registry,"{");
            CheckWrongCharacterRejected(root);
            UserData.Write(registry,saved.Replace("\"Version\":2","\"Version\":1"));
            CheckWrongCharacterRejected(root);
            UserData.Write(registry,saved.Replace(fresh.ActiveId,"../escape"));
            CheckWrongCharacterRejected(root);
            UserData.Write(registry,saved.Replace(fresh.ActiveId,alternate.ActiveId));
            CheckWrongCharacterRejected(root);
            File.Delete(registry);
            CheckWrongCharacterRejected(root);
            CheckFirstAssignmentRetry(fixture.CreateSubdirectory("first-lock").FullName);
            CheckDeliberateStashRetry(root);
            LateSaveChecks.CheckPendingSwitch(fixture.CreateSubdirectory("report-switch"));
        } finally { fixture.Delete(true); }
        Console.WriteLine("PASS fixed character roster, first legacy claim, guarded restart, offline archives and fresh reselection");
    }

    static void CheckFirstAssignmentRetry(string root){
        // A crash after the unassigned bootstrap and before the first
        // replacement leaves a valid list. Lock that replacement on retry.
        string path=Path.Combine(root,"characters.json");
        UserData.Write(path,"{\"Version\":2,\"ActiveId\":\"legacy\",\"Profiles\":[],\"Archived\":[]}");
        var original=CharacterProfiles.Load(root);
        using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            try { original.Save(original.Add("Hugo"));throw new Exception("Locked first assignment succeeded."); }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
            CheckProfile(Directory.Exists(Path.Combine(root,"Characters")) && CharacterProfiles.Load(root).Active==null,
                "A failed first assignment wedged an unassigned registry or lost its marker.");
        }
        var chosen=original.Save(original.Add("Hugo"));
        CheckProfile(chosen.Active is {Id:CharacterProfiles.LegacyId,Name:"Hugo"} && chosen.DataRoot==root,
            "The first hero could not be assigned after unlocking.");
    }

    static void CheckDeliberateStashRetry(string root){
        string path=Path.Combine(root,"stash-retry.json");
        var old=new Storage {Used=1,Capacity=3,Slots=new(){[1]=new("Flour",1,1)}};
        var next=new Storage {Used=1,Capacity=3,Slots=new(){[1]=new("Flour",1,2)}};
        var writer=new HubPerformance();
        foreach(var mode in new[]{"complete","partial","cached","partial-file","missing-file","invalid-file"}){
            bool complete=mode=="complete";
            old.Used=mode=="partial-file"?2:1;
            old.History=[new(DateTime.Today,1,null,1,3)];
            UserData.SaveJson(path,old);
            string original=File.ReadAllText(path);
            next.Used=complete || mode=="cached"?1:2;
            next.Cached=mode=="cached"?[1]:[];
            next.History=[];
            next.HistoryPending=mode=="cached";
            var save=new StorageSave(path,next,false,null);
            long now=0;
            using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){
                save.Queue(writer);
                writer.Drain();
                for(int attempt=0;attempt<3;attempt++){
                    save.Retry(writer,now+=20000);
                    writer.Drain();
                }
                save.Retry(writer,now,immediate:true);
                writer.Drain();
                CheckProfile(save.Status==StorageSave.State.Failed,"A locked stash allowed a switch.");
            }
            if(mode=="missing-file")File.Delete(path);
            if(mode=="invalid-file")UserData.Write(path,"{");
            save.Retry(writer,now+=20000);
            writer.Drain();
            CheckProfile(save.Status==StorageSave.State.Failed,"Automatic stash retries exceeded their budget.");
            save.Retry(writer,now,immediate:true);
            writer.Drain();
            if(mode=="invalid-file"){
                CheckProfile(save.Status==StorageSave.State.Failed && File.ReadAllText(path)=="{",
                    "An estimate replaced an unreadable stash.");
                UserData.Write(path,original);
                save.Retry(writer,now,immediate:true);
                writer.Drain();
            }
            if(mode is "partial" or "cached" or "invalid-file")
                CheckProfile(save.Status==StorageSave.State.Retained && File.ReadAllText(path)==original &&
                    save.Recover()?.Vendor==1,"An estimate failed to recover a complete stash.");
            else
                CheckProfile(save.Status==StorageSave.State.Saved && UserData.ReadJson<Storage>(path).Vendor==2 &&
                    (mode!="partial-file" || UserData.ReadJson<Storage>(path).History.Count==1),
                    $"A deliberate switch failed to save {mode} after unlocking.");
        }
    }

    static void SaveCharacterFixture(string root,int value,string trader,int rank){
        var stash=new Storage {Used=1,Capacity=3,Seen=DateTime.Today,Slots=new(){[1]=new("Flour",1,value)},
            History=[new(DateTime.Today,value,null,1,3)]};
        UserData.SaveJson(Path.Combine(root,"general-storage.json"),stash);
        UserData.SaveJson(Path.Combine(root,"weapon-storage.json"),stash);
        UserData.SaveJson(Path.Combine(root,"wishlist.json"),new Dictionary<string,Plan>{{"Flour",new(value)}});
        UserData.Write(Path.Combine(root,"TraderProfile.txt"),trader);
        var now=DateTimeOffset.Now;
        var visit=new TraderSnapshot(now,"Live","DummyVendor",rank,now.AddHours(1),[],[]);
        UserData.SaveJson(Path.Combine(root,trader=="Main"?"TraderHistory":"TraderHistory-2","fixture.json"),new[]{visit});
        string reports=Path.Combine(root,"Reports");
        AppendRun(Path.Combine(reports,"history.txt"),new Expedition {
            id=CharacterFixtureRaid,result="Extracted",value=value,partial=true
        });
        UserData.Write(TimeFile(reports,CharacterFixtureRaid),value.ToString());
        UserData.Write(Path.Combine(root,"Logs",CharacterFixtureRaid+".txt"),"  VALUE NOTE  "+value);
    }

    static void RestartFixture(string root,string operation,string hero,string expectedHero,int value){
        string marker=Path.Combine(root,"replacement-started");
        string released=Path.Combine(root,"replacement-released");
        File.Delete(marker);
        File.Delete(released);
        var info=new ProcessStartInfo(Application.ExecutablePath){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
        };
        info.ArgumentList.Add(CharacterRelay);
        info.ArgumentList.Add(operation);
        info.ArgumentList.Add(hero);
        info.Environment[CharacterFixtureRoot]=root;
        info.Environment[CharacterFixtureHero]=expectedHero;
        info.Environment[CharacterFixtureValue]=value.ToString();
        using var relay=Process.Start(info);
        try {
            string ready=relay.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)).GetAwaiter().GetResult();
            CheckProfile(ready==(value<0?"blocked":"ready"),"Character handoff reached the wrong outcome.");
            CheckProfile(!SpinWait.SpinUntil(()=>File.Exists(released),TimeSpan.FromMilliseconds(300)) &&
                (value<0 || !relay.HasExited),"Child opened profile before parent exited.");
        } finally { relay.StandardInput.Close(); }
        CheckProfile(relay.WaitForExit(15000) && relay.ExitCode==0,"Restart parent did not exit.");
        if(value>=0)CheckProfile(SpinWait.SpinUntil(()=>File.Exists(marker),TimeSpan.FromSeconds(15)),
            "Restart child did not open selected fixture.");
    }

    internal static int RelayCharacterRestart(string operation,string hero){
        var profiles=CharacterProfiles.Load(Path.GetDirectoryName(positionFile));
        var target=operation switch {
            "add"=>profiles.Add(hero),
            "select"=>profiles.Select(hero),
            "remove"=>profiles.Remove(hero),
            _=>throw new ArgumentException("Unknown fixture operation.")
        };
        try {
            StartCharacterRestart(Application.ExecutablePath,target.ActiveId,()=>SaveCharacterSelection(profiles,target));
        } catch(IOException) when(Environment.GetEnvironmentVariable(CharacterFixtureValue)=="-1"){
            Console.WriteLine("blocked");
            return 0;
        }
        Console.WriteLine("ready");
        Console.ReadLine();
        return 0;
    }

    internal static int CheckRestartedCharacter(string[] args){
        string id=WaitForCharacterParent(args);
        if(id==null)return 1;
        string root=Path.GetDirectoryName(positionFile);
        UserData.Write(Path.Combine(root,"replacement-released"),"released");
        Init();
        LoadDigits();
        CheckProfile(LoadTrackerState(id,false),"Replacement could not read selected character.");
        bool legacy=id==CharacterProfiles.LegacyId;
        string expected=legacy?root:Path.Combine(root,"Characters",id);
        if(!legacy){
            try{
                Directory.Move(expected,expected+"-moved");
                throw new Exception("Active character directory could be moved during tracking.");
            }catch(IOException){}
        }
        string hero=Environment.GetEnvironmentVariable(CharacterFixtureHero)??"";
        int value=int.Parse(Environment.GetEnvironmentVariable(CharacterFixtureValue));
        using var tracker=new Loot();
        try {
            bool matchingLog=hero.Length==0?tracker.logFile==null:
                Path.GetDirectoryName(tracker.logFile)==Path.Combine(expected,"Logs");
            CheckProfile(tracker.reportFolder==Path.Combine(expected,"Reports") &&
                matchingLog &&
                sessionDir.Value.StartsWith(Path.Combine(expected,"Logs","Sessions")+Path.DirectorySeparatorChar),
                "Logs and reports diverged from selected character.");
            CheckProfile(!setup.Sound && tracker.Pilot.Configured && tracker.Pilot.Mode==0 &&
                SetupPath==Path.Combine(root,"quick-setup.json"),"App preferences or public consent switched with character.");
            CheckProfile(tracker.ActiveCharacterName==hero && tracker.NeedsCharacter==(hero.Length==0),
                "Displayed hero does not match the saved selection.");
            if(value==0){
                CheckProfile(tracker.storage.Capacity==0 && tracker.weaponStorage.Capacity==0 &&
                    tracker.journal.Count==0 && wishes.Count==0 &&
                    TraderJournal.Load(tracker.HistoryDirectory,out _).Length==0,"Fresh character inherited personal data.");
            }else{
                CheckProfile(tracker.storage.Vendor==value && tracker.storage.History.Single().Vendor==value &&
                    tracker.weaponStorage.Vendor==value && tracker.weaponStorage.History.Single().Vendor==value &&
                    wishes["Flour"].Crafts==value,"Stash, history or wishlist read the wrong character.");
                var raid=tracker.journal.Single();
                tracker.ReadNote(raid);
                CheckProfile(raid.value==value && raid.minutes==value && raid.note==value.ToString(),
                    "Raid or sidecar read the wrong character.");
                CheckProfile(tracker.ActiveTraderProfile==(legacy?"Second":"Main") &&
                    TraderJournal.Load(tracker.HistoryDirectory,out _).Single().Rank==(legacy?2:4),
                    "Trader selection, ranks or history read the wrong character.");
            }
            CheckProfile(!tracker.CharacterSwitchBlocked,"Idle launch blocked switching.");
            var now=DateTime.UtcNow;
            tracker.cycle.Observe(EntrySignal.Queue,true,now);
            tracker.cycle.Observe(EntrySignal.Queue,true,now.AddMilliseconds(120));
            CheckProfile(tracker.CharacterSwitchBlocked,"A pending raid queue allowed switching.");
            tracker.cycle=new();
            tracker.start=new();
            CheckProfile(tracker.CharacterSwitchBlocked,"Active raid allowed switching.");
            tracker.reported=true;
            tracker.savingRun=true;
            CheckProfile(tracker.CharacterSwitchBlocked,"Pending raid save allowed switching.");
        }finally{
            tracker.pilot?.Dispose();
            tracker.hubPerf.Drain();
            activeFolder?.Dispose();
        }
        UserData.Write(Path.Combine(root,"replacement-started"),"started");
        return 0;
    }
}
