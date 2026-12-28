// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

internal sealed record CharacterProfile(string Id,string Name);

internal sealed class CharacterProfiles {
    internal const string LegacyId="legacy",DefaultName="Main";
    internal const int NameLimit=48;
    const string RegistryFile="characters.json",ProfileFolder="Characters";
    sealed record Registry(int Version,string ActiveId,CharacterProfile[] Profiles);
    readonly string root;
    readonly Registry state;

    CharacterProfiles(string root,Registry state){
        this.root=root;
        this.state=state;
    }

    internal CharacterProfile Active=>state.Profiles.First(p=>p.Id==state.ActiveId);
    internal IReadOnlyList<CharacterProfile> Profiles=>Array.AsReadOnly(state.Profiles);
    internal string DataRoot=>state.ActiveId==LegacyId?root:Path.Combine(root,ProfileFolder,state.ActiveId);
    internal static bool ValidId(string id)=>id==LegacyId ||
        Guid.TryParseExact(id,"N",out var guid) && id==guid.ToString("N");

    static bool ValidName(string name)=>!string.IsNullOrWhiteSpace(name) &&
        name.Length<=NameLimit && name==name.Trim() && !name.Any(char.IsControl);

    static Registry Validate(Registry value){
        if(value is not {Version:1,Profiles.Length:>0} ||
           value.Profiles.Any(p=>p==null || !ValidId(p.Id) || !ValidName(p.Name)) ||
           value.Profiles.Select(p=>p.Id).Distinct().Count()!=value.Profiles.Length ||
           value.Profiles.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=value.Profiles.Length ||
           !value.Profiles.Any(p=>p.Id==LegacyId) || !value.Profiles.Any(p=>p.Id==value.ActiveId))
            throw new InvalidDataException("Invalid character list or selection.");
        return value;
    }

    internal static CharacterProfiles Load(string root){
        try {
            return new(root,Validate(UserData.ReadJson<Registry>(Path.Combine(root,RegistryFile))));
        } catch(Exception e) when(e is FileNotFoundException or DirectoryNotFoundException){
            // A missing list is a first launch only when no character folders exist.
            if(Attributes(Path.Combine(root,ProfileFolder))!=null)
                throw new InvalidDataException("Character list is missing.",e);
            return new(root,new(1,LegacyId,[new(LegacyId,DefaultName)]));
        }
    }

    static FileAttributes? Attributes(string path){
        try { return File.GetAttributes(path); }
        catch(Exception e) when(e is FileNotFoundException or DirectoryNotFoundException){return null;}
    }

    static void CheckDirectory(string path){
        if(Attributes(path) is FileAttributes attributes &&
           (attributes&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=FileAttributes.Directory)
            throw new InvalidDataException("Invalid character data folder.");
    }

    internal void PrepareActiveDirectory(){
        if(state.ActiveId==LegacyId)return;
        CheckDirectory(Path.Combine(root,ProfileFolder));
        CheckDirectory(DataRoot);
        Directory.CreateDirectory(DataRoot);
    }

    internal string NameError(string name,string id=null){
        if(!ValidName(name))return $"Enter a name from 1 to {NameLimit} characters.";
        return state.Profiles.Any(p=>p.Id!=id && StringComparer.OrdinalIgnoreCase.Equals(p.Name,name))?
            "A character already has that name.":null;
    }

    internal CharacterProfiles Add(string name,out CharacterProfile profile){
        profile=new(Guid.NewGuid().ToString("N"),name);
        return Save(state with {Profiles=[..state.Profiles,profile]});
    }

    internal CharacterProfiles Rename(string id,string name)=>Save(state with {
        Profiles=state.Profiles.Select(p=>p.Id==id?p with {Name=name}:p).ToArray()
    });

    internal void Select(string id){
        var next=new CharacterProfiles(root,Validate(state with {ActiveId=id}));
        next.PrepareActiveDirectory();
        Save(next.state);
    }

    CharacterProfiles Save(Registry next){
        Validate(next);
        var saved=Load(root).state;
        if(saved.ActiveId!=state.ActiveId || !saved.Profiles.SequenceEqual(state.Profiles))
            throw new IOException("Character list changed. Reopen the character manager.");
        UserData.SaveJson(Path.Combine(root,RegistryFile),next);
        return new(root,next);
    }
}
