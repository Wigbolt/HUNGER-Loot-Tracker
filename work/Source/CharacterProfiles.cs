// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

internal sealed record CharacterProfile(string Id,string Name);

internal sealed class CharacterProfiles {
    internal const string LegacyId="legacy";
    internal static readonly IReadOnlyList<string> Roster=Array.AsReadOnly(
        new[]{"Eva","Gabriel","Hugo","Marie","Otto","Serine"});
    const string RegistryFile="characters.json",ProfileFolder="Characters";
    sealed record Registry(int Version,string ActiveId,CharacterProfile[] Profiles,CharacterProfile[] Archived);
    readonly string root;
    readonly Registry state;

    CharacterProfiles(string root,Registry state){
        this.root=root;
        this.state=state;
    }

    internal string ActiveId=>state.ActiveId;
    internal CharacterProfile Active=>state.Profiles.FirstOrDefault(p=>p.Id==ActiveId);
    internal IReadOnlyList<CharacterProfile> Profiles=>Array.AsReadOnly(state.Profiles);
    internal CharacterProfile Find(string hero)=>Array.Find(state.Profiles,p=>p.Name==hero);
    internal bool FirstAssignment=>ActiveId==LegacyId && state.Profiles.Length==0;
    internal string DataRoot=>ActiveId==LegacyId?root:Path.Combine(root,ProfileFolder,ActiveId);
    internal static bool ValidId(string id)=>id==LegacyId ||
        Guid.TryParseExact(id,"N",out var guid) && id==guid.ToString("N");

    static Registry Validate(Registry value){
        if(value is not {Version:2,Profiles:not null,Archived:not null} || !ValidId(value.ActiveId))
            throw new InvalidDataException("Invalid or incompatible character list.");
        var records=value.Profiles.Concat(value.Archived).ToArray();
        if(records.Any(p=>p==null || !ValidId(p.Id) || !Roster.Contains(p.Name)) ||
           records.Select(p=>p.Id).Distinct().Count()!=records.Length ||
           value.Profiles.Select(p=>p.Name).Distinct().Count()!=value.Profiles.Length ||
           (records.Length>0 && !records.Any(p=>p.Id==LegacyId)) ||
           value.Archived.Any(p=>p.Id==value.ActiveId) ||
           (value.Profiles.Length>0 && !value.Profiles.Any(p=>p.Id==value.ActiveId)) ||
           (value.Profiles.Length==0 && (value.ActiveId==LegacyId)!=(records.Length==0)))
            throw new InvalidDataException("Invalid character roster or selection.");
        return value;
    }

    internal static CharacterProfiles Load(string root){
        CharacterProfiles result;
        try {
            result=new(root,Validate(UserData.ReadJson<Registry>(Path.Combine(root,RegistryFile))));
        } catch(Exception e) when(e is FileNotFoundException or DirectoryNotFoundException){
            // The profile folder also marks a legacy-only assignment.
            if(Attributes(Path.Combine(root,ProfileFolder))!=null)
                throw new InvalidDataException("Character list is missing.",e);
            return new(root,new(2,LegacyId,[],[]));
        }
        result.PrepareActiveDirectory();
        return result;
    }

    static FileAttributes? Attributes(string path){
        try { return File.GetAttributes(path); }
        catch(Exception e) when(e is FileNotFoundException or DirectoryNotFoundException){return null;}
    }

    static void CheckDirectory(string path,bool required=false){
        if(Attributes(path) is not FileAttributes attributes){
            if(required)throw new MissingFolder(path);
            return;
        }
        if((attributes&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=FileAttributes.Directory)
            throw new InvalidDataException("Invalid character data folder.");
    }

    internal sealed class MissingFolder(string path):IOException(
        $"Buddy cannot find the character folder. Restore it from your backup and try again.\n\n{path}");

    internal void PrepareActiveDirectory(bool create=false){
        if(FirstAssignment)return;
        string folder=Path.Combine(root,ProfileFolder);
        string active=ActiveId==LegacyId?folder:DataRoot;
        CheckDirectory(folder);
        if(active!=folder)CheckDirectory(active,required:!create);
        if(create || ActiveId==LegacyId)Directory.CreateDirectory(active);
    }

    internal CharacterProfiles Add(string hero){
        if(!Roster.Contains(hero))throw new ArgumentException("Choose a hero from the character roster.",nameof(hero));
        if(Find(hero)!=null)throw new InvalidOperationException("That hero already has a character slot.");
        string id=state.Profiles.Length==0?ActiveId:NewId();
        return With(state with {ActiveId=id,Profiles=[..state.Profiles,new(id,hero)]});
    }

    internal CharacterProfiles Select(string hero){
        var profile=Find(hero)??throw new InvalidOperationException("This character has no slot.");
        return With(state with {ActiveId=profile.Id});
    }

    internal CharacterProfiles Remove(string hero){
        var profile=Find(hero)??throw new InvalidOperationException("This character has no slot.");
        var remaining=Profiles.Where(p=>p!=profile).ToArray();
        string id=profile.Id==ActiveId?(remaining.FirstOrDefault()?.Id??NewId()):ActiveId;
        // Retire the ID in the same commit that changes selection. This keeps
        // legacy files and existing profile folders available for manual recovery.
        return With(state with {ActiveId=id,Profiles=remaining,Archived=[..state.Archived,profile]});
    }

    string NewId(){
        string id;
        do{id=Guid.NewGuid().ToString("N");}
        while(id==ActiveId || state.Profiles.Any(p=>p.Id==id) || state.Archived.Any(p=>p.Id==id) ||
              Attributes(Path.Combine(root,ProfileFolder,id))!=null);
        return id;
    }

    CharacterProfiles With(Registry next)=>new(root,Validate(next));

    internal CharacterProfiles Save(CharacterProfiles next){
        if(next.root!=root)throw new InvalidOperationException("Character lists have different roots.");
        var saved=Load(root).state;
        if(saved.ActiveId!=ActiveId || !saved.Profiles.SequenceEqual(state.Profiles) ||
           !saved.Archived.SequenceEqual(state.Archived))
            throw new IOException("Character list changed. Reopen Buddy and try again.");
        string path=Path.Combine(root,RegistryFile);
        // Publish a valid unassigned list before creating the durable marker.
        // If the final replacement fails, the first choice can still be retried.
        if(FirstAssignment && next.Active!=null && Attributes(path)==null)UserData.SaveJson(path,state);
        // Only a newly allocated ID may start empty, including the vacant
        // slot allocated after the last character is removed.
        next.PrepareActiveDirectory(next.ActiveId!=ActiveId && !Profiles.Any(p=>p.Id==next.ActiveId));
        UserData.SaveJson(path,next.state);
        return next;
    }
}
