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
            CheckProfile(original.DataRoot==root && original.Active.Name=="Main" &&
                !File.Exists(registry),"Legacy data should remain in place on first launch.");
            SaveCharacterFixture(root,7,"Second",2);
            SetupStore.Save(Path.Combine(root,"quick-setup.json"),new SetupOptions {Sound=false});
            UserData.Write(Path.Combine(root,"TraderCommunity","participation.txt"),"0");

            var added=original.Add("Alt / 夜",out var alternate);
            CheckProfile(added.NameError("ALT / 夜")!=null &&
                added.NameError(new string('m',CharacterProfiles.NameLimit+1))!=null,"Invalid names accepted.");
            var renamed=added.Rename(alternate.Id,new string('W',CharacterProfiles.NameLimit));
            CheckProfile(CharacterProfiles.Load(root).Profiles.Single(p=>p.Id==alternate.Id).Name.Length==
                CharacterProfiles.NameLimit,"Renaming changed the ID or truncated the name.");
            CheckProfile(renamed.Active.Id==CharacterProfiles.LegacyId,"Adding and renaming should keep the active selection.");

            string alternateRoot=Path.Combine(root,"Characters",alternate.Id);
            CheckProfile(!Directory.Exists(alternateRoot),"Adding a character copied existing data.");
            RestartFixture(root,alternate.Id);
            CheckProfile(CharacterProfiles.Load(root).DataRoot==alternateRoot,"Active alternate was not remembered.");
            SaveCharacterFixture(alternateRoot,11,"Main",4);
            RestartFixture(root,CharacterProfiles.LegacyId);
            RestartFixture(root,alternate.Id);
            CheckProfile(UserData.ReadJson<Storage>(Path.Combine(root,"general-storage.json")).Vendor==7,
                "Alternate writes reached the legacy stash.");

            string saved=File.ReadAllText(registry);
            using(var locked=File.Open(registry,FileMode.Open,FileAccess.Read,FileShare.None))
                CheckWrongCharacterRejected(root);
            UserData.Write(registry,"{");
            CheckWrongCharacterRejected(root);
            UserData.Write(registry,saved.Replace("\"ActiveId\":\""+alternate.Id+"\"","\"ActiveId\":\"missing\""));
            CheckWrongCharacterRejected(root);
            UserData.Write(registry,saved.Replace(alternate.Id,"../escape"));
            CheckWrongCharacterRejected(root);
            File.Delete(registry);
            CheckWrongCharacterRejected(root);
        } finally { fixture.Delete(true); }
        Console.WriteLine("PASS character restart, legacy paths, isolated personal data, and invalid selection");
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

    static void RestartFixture(string root,string id){
        string marker=Path.Combine(root,"restarted-"+id);
        string released=Path.Combine(root,"released-"+id);
        File.Delete(marker);
        File.Delete(released);
        var info=new ProcessStartInfo(Application.ExecutablePath){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
        };
        info.ArgumentList.Add(CharacterRelay);
        info.ArgumentList.Add(id);
        info.Environment[CharacterFixtureRoot]=root;
        using var relay=Process.Start(info);
        try {
            string ready=relay.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)).GetAwaiter().GetResult();
            CheckProfile(ready=="ready","Could not commit character handoff.");
            CheckProfile(!SpinWait.SpinUntil(()=>File.Exists(released),TimeSpan.FromMilliseconds(300)) &&
                !relay.HasExited,"Child opened profile before parent exited.");
        } finally { relay.StandardInput.Close(); }
        CheckProfile(relay.WaitForExit(15000) && relay.ExitCode==0,"Restart parent did not exit.");
        CheckProfile(SpinWait.SpinUntil(()=>File.Exists(marker),TimeSpan.FromSeconds(15)),
            "Restart child did not open selected fixture.");
    }

    internal static int RelayCharacterRestart(string id){
        var profiles=CharacterProfiles.Load(Path.GetDirectoryName(positionFile));
        StartCharacterRestart(Application.ExecutablePath,id,()=>profiles.Select(id));
        Console.WriteLine("ready");
        Console.ReadLine();
        return 0;
    }

    internal static int CheckRestartedCharacter(string[] args){
        string id=WaitForCharacterParent(args);
        if(id==null)return 1;
        string root=Path.GetDirectoryName(positionFile);
        UserData.Write(Path.Combine(root,"released-"+id),"released");
        Init();
        LoadDigits();
        CheckProfile(LoadTrackerState(id,false),"Replacement could not read selected character.");
        bool legacy=id==CharacterProfiles.LegacyId;
        string expected=legacy?root:Path.Combine(root,"Characters",id);
        using var tracker=new Loot();
        try {
            CheckProfile(tracker.reportFolder==Path.Combine(expected,"Reports") &&
                Path.GetDirectoryName(tracker.logFile)==Path.Combine(expected,"Logs") &&
                sessionDir.Value.StartsWith(Path.Combine(expected,"Logs","Sessions")+Path.DirectorySeparatorChar),
                "Logs and reports diverged from selected character.");
            CheckProfile(!setup.Sound && tracker.Pilot.Configured && tracker.Pilot.Mode==0 &&
                SetupPath==Path.Combine(root,"quick-setup.json"),"App preferences or public consent switched with character.");
            CheckProfile(tracker.ActiveCharacterName==(legacy?"Main":new string('W',CharacterProfiles.NameLimit)),
                "Displayed character does not match the saved name.");
            int value=legacy?7:11;
            if(!legacy && !File.Exists(Storage.FileName)){
                CheckProfile(tracker.storage.Capacity==0 && tracker.weaponStorage.Capacity==0 &&
                    tracker.journal.Count==0 && wishes.Count==0 &&
                    TraderJournal.Load(tracker.HistoryDirectory,out _).Length==0,"Fresh character inherited personal data.");
            }else{
                CheckProfile(tracker.storage is { } storage && storage.Vendor==value && storage.History.Single().Vendor==value &&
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
            tracker.start=new();
            CheckProfile(tracker.CharacterSwitchBlocked,"Active raid allowed switching.");
            tracker.reported=true;
            tracker.savingRun=true;
            CheckProfile(tracker.CharacterSwitchBlocked,"Pending raid save allowed switching.");
        }finally{
            tracker.pilot?.Dispose();
            tracker.hubPerf.Drain();
        }
        UserData.Write(Path.Combine(root,"restarted-"+id),"started");
        return 0;
    }
}
