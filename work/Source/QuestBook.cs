// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

partial class Loot {
    static string QuestItem(string name)=>name;
    enum QuestState { Available, Tracking, Done }
    sealed record QuestGoal(string Name,Dictionary<string,int> Items,QuestState State=QuestState.Available,
        string Id=null, DateTime? Observed=null,bool Locked=false);
    sealed record QuestNeed(string Item,long Required,long Seen,bool Partial){
        public long Missing=>Math.Max(0,Required-Seen);
    }
    static List<QuestGoal> LegacyGoals(){
        var goals=new List<QuestGoal>();
        void Add(string en,params (string item,int count)[] needs)=>
            goals.Add(new(en,needs.ToDictionary(x=>x.item,x=>x.count)));
        Add("Piro · Tissue and Blood",("Dreg Head",10),("Waif Head",10),("Bloat Spine",5),
            ("Shambler Hand",5),("Brute Foot",1),("Drooler Jaw",1));
        Add("Piro · Under The Skin",("Seamstress Needle",5),("Glass Vial",1),("Sealed Bloodbag",1),("Silver Dish",1));
        Add("Piro · Of Blight and Bezoars",("Bezoar",3),("Hartshorn",2),("Arsenic",1));
        Add("Eloise · Bare Necessities",("Saltpetre",20),("Tallow Balm",10),("Damp Rag",5));
        Add("Eloise · Last Embers",("Charcoal",15));
        Add("Eloise · Making Dough",("Flour",10));
        Add("Mr Sweet · A Touch Of Bribery",("China Bowl",1),("Opium",1),("Opium Pipe",1));
        Add("Mr Sweet · Sweet Lubrication",("Tavern Wine",3),("Thin Mead",3));
        Add("Mr Sweet · A Long Boy",("Longboy",1));
        Add("Reynauld · Bearing Arms",("Heavy Ammunition",10));
        Add("Louis · Gardon's Gambit",("Fresh Egg",5));
        Add("Louis · Child's Play",("Thick Branch",2));
        return goals;
    }
    static readonly Lazy<QuestDef[]> questDefinitions=new(QuestCatalog);
    static string QuestTitle(QuestDef q)=>q.English;
    static string QuestNpc(string giver)=>giver;
    static string GoalName(QuestDef q)=>QuestNpc(q.Giver)+" · "+QuestTitle(q);
    static List<QuestGoal> StoryGoals()=>questDefinitions.Value.Select(q=>new QuestGoal(GoalName(q),new(q.Items),Id:q.Id)).ToList();

    // Only the original built-in rows predate stable identifiers. A user-created
    // goal may share a title with a newly added quest and must stay independent.
    static List<QuestGoal> ReadGoals(string path){
        List<QuestGoal> goals;
        try{goals=UserData.ReadJson<List<QuestGoal>>(path);}
        catch(Exception e) when(e is FileNotFoundException or DirectoryNotFoundException){return StoryGoals();}
        if(goals==null || goals.Count==0 || goals.Any(q=>q==null || string.IsNullOrWhiteSpace(q.Name) ||
            !Enum.IsDefined(q.State) || q.Items==null || q.Items.Any(p=>string.IsNullOrWhiteSpace(p.Key) || p.Value is <1 or >9999)))
            throw new InvalidDataException();
        var legacy=LegacyGoals();
        if(goals.Count>=legacy.Count && goals.All(g=>g.Id==null) &&
            legacy.Select((g,i)=>g.Name==goals[i].Name).All(ok=>ok)){
            for(int i=0;i<legacy.Count;i++){
                var def=questDefinitions.Value.Single(d=>d.English==legacy[i].Name.Split(" · ")[1]);
                goals[i]=goals[i] with {Id=def.Id,Locked=goals[i].State!=QuestState.Available};
            }
        }
        var byId=new Dictionary<string,QuestGoal>();
        foreach(var g in goals)
            if(g.Id!=null && !byId.TryAdd(g.Id,g))throw new InvalidDataException();
        var result=StoryGoals();
        for(int i=0;i<result.Count;i++)
            if(byId.Remove(result[i].Id,out var prior))result[i]=prior with {Name=result[i].Name};
        result.AddRange(goals.Where(g=>g.Id==null || byId.ContainsKey(g.Id)));
        return result;
    }
    static QuestNeed[] QuestNeeds(IEnumerable<QuestGoal> goals,Storage general,Storage weapons){
        var stores=new[]{general,weapons};
        var owned=stores.SelectMany(s=>s.Slots.Where(p=>s.Confirmed(p.Key))).ToLookup(p=>p.Value.Name,p=>p.Value.Units);
        bool partial=stores.Any(s=>!s.Complete || s.Cached.Count!=0);
        return goals.SelectMany(q=>q.Items).GroupBy(p=>p.Key)
            .Select(g=>new QuestNeed(g.Key,g.Sum(p=>(long)p.Value),owned[g.Key].Sum(n=>(long)n),partial))
            .OrderByDescending(n=>n.Missing>0).ThenBy(n=>QuestItem(n.Item)).ToArray();
    }
}
