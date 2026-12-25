// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;

partial class Loot {
    record Plan(int Crafts=1);
    // Keep small batches easy to select. +/- still supports existing plans through 999.
    readonly record struct BatchSlider(Rectangle Bounds,int Stock=0){
        int Range=>Math.Max(50,Stock)-1;
        public int Preset=>Stock>0?Stock:50;
        public string Label=>Stock>0?$"Max ({Stock})":"Max (50)";
        public Rectangle Minus=>new(Bounds.X+66,Bounds.Y,Bounds.Height,Bounds.Height);
        int MaxWidth=>Bounds.Width<400?78:94;
        public Rectangle Max=>new(Bounds.Right-MaxWidth,Bounds.Y,MaxWidth,Bounds.Height);
        public Rectangle Plus=>new(Max.Left-8-Bounds.Height,Bounds.Y,Bounds.Height,Bounds.Height);
        public Rectangle Track=>Rectangle.FromLTRB(Minus.Right+8,Bounds.Y,Plus.Left-54,Bounds.Bottom);
        public int At(int x)=>1+(int)Math.Round(Range*Math.Clamp((x-Track.Left-8d)/Math.Max(1,Track.Width-16),0,1));
        public int Center(int count)=>Track.Left+8+(int)Math.Round(Math.Min(count-1,Range)*(Track.Width-16)/(double)Range);
        public void Draw(Graphics g,int crafts){
            var state=g.Save();
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int y=Track.Top+Track.Height/2,x=Center(crafts);
            using var track=new SolidBrush(Color.FromArgb(86,83,75));
            using var fill=new SolidBrush(AtlasGold);
            g.FillRectangle(track,Track.X+8,y-2,Track.Width-16,4);
            g.FillRectangle(fill,Track.X+8,y-2,x-Track.X-8,4);
            g.FillEllipse(fill,x-7,y-7,14,14);
            g.Restore(state);
        }
    }
    static readonly Lazy<Dictionary<string,long?>> sellPrices=new(()=>products.Where(p=>!p.skin)
        .GroupBy(p=>p.name,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,
            g=>g.First().UnitPrice>0 && g.All(p=>p.UnitPrice==g.First().UnitPrice)?(long?)g.First().UnitPrice:null,
            StringComparer.OrdinalIgnoreCase));
    static long? ValueOf(string name)=>sellPrices.Value.GetValueOrDefault(name);
    static CraftingRules.Quote Estimate(string name,Plan plan)=>
        CraftingRules.Estimate(Catalog.Recipes[name].Parts,plan.Crafts,ValueOf(name),ValueOf);
    static Dictionary<string,Plan> wishes=new();
    static Dictionary<string,int> needed=new();
    static string WishlistPath=>Path.Combine(Path.GetDirectoryName(positionFile),"wishlist.json");
    static bool wishReadError;
    static Dictionary<string,int> MaterialTargets(){
        var totals=new Dictionary<string,int>();
        foreach(var pair in wishes){
            if(!Catalog.Recipes.TryGetValue(pair.Key,out var recipe) ||
                setup.Hidden.Contains(recipe.Job))continue;
            CraftingRules.AddMaterials(totals,recipe.Parts,pair.Value.Crafts);
        }
        // A pin marks interest. Never double count a material already required.
        foreach(var key in wishes.Keys)
            if(Plain(key)!=key)totals.TryAdd(Plain(key),1);
        return totals;
    }
    static void RefreshNeeded()=>needed=MaterialTargets();
    static bool MarkedMaterial(string name)=>setup.WishlistMarks && needed.ContainsKey(name);
    static void LoadWishlist(string path){
        try{
            var saved=File.Exists(path)?UserData.ReadJson<Dictionary<string,Plan>>(path):new();
            if(saved==null || saved.Values.Any(p=>p==null || p.Crafts is <1 or >999))
                throw new JsonException();
            wishes=saved;
            wishReadError=false;
            RefreshNeeded();
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){
            WarnOnce("Wishlist load",e);
            wishReadError=true;
        }
    }
    static bool ChangeWish(string path,string name,Plan plan){
        if(wishReadError)return false;
        var next=new Dictionary<string,Plan>(wishes);
        if(plan==null)next.Remove(name);else next[name]=plan;
        try{
            UserData.SaveJson(path,next);
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
            WarnOnce("Wishlist save",e);
            return false;
        }
        wishes=next;
        RefreshNeeded();
        return true;
    }
    static void WishStar(Graphics g,float x,float y,float radius,bool saved=true){
        var points=new PointF[10];
        for(int i=0;i<points.Length;i++){
            double angle=i*Math.PI/5-Math.PI/2;
            float r=i%2==0?radius:radius*.46f;
            points[i]=new PointF(x+(float)Math.Cos(angle)*r,y+(float)Math.Sin(angle)*r);
        }
        if(saved)g.FillPolygon(Brushes.Goldenrod,points);
        g.DrawPolygon(saved?Pens.Wheat:Pens.Gray,points);
    }

    sealed partial class RecipeBook {
        const string Saved="Wishlist",Materials="Materials";
        const int GainTop=194,GainHeight=74,TableGap=12;
        const int PartY=GainTop+GainHeight+TableGap+28;
        int PartH=>names.Length==0 || Detail!=null?42:Assist?Math.Min(64,(Overview?279:144)/Catalog.Recipes[names[selected]].Parts.Count):Math.Min(68,(batch.Bounds.Top-PartY-34-12)/(Catalog.Recipes[names[selected]].Parts.Count+1));
        static readonly Rectangle WishTab=new(824,15,190,44),MaterialTab=new(1028,15,191,44),
            BackBox=new(348,15,150,44),TrackBox=new(846,640,547,45);
        static readonly Rectangle RemoveBox=new(1135,640,258,45);
        BatchSlider batch=>new(new Rectangle(846,560,547,36),
            Assist && names?.Length>0 && Detail==null?assistant.Preset(names[selected]):0);
        string dragRecipe;
        void SetCrafts(string name,int value){
            int crafts=Math.Clamp(value,1,999);
            if(Current(name).Crafts==crafts)return;
            drafts[name]=new Plan(crafts);
            Invalidate();
        }
        readonly Dictionary<string,Plan> drafts=new();
        readonly Stack<(string scope,string query,string name,int first,string info,int page,CraftFilter filter)> trail=new();
        string savePath=WishlistPath;
        bool savingFailed;
        Plan Current(string name)=>drafts.GetValueOrDefault(name)??wishes.GetValueOrDefault(name)??new Plan();
        void OpenPart(string name){
            if(!all.Contains(name))return;
            Remember();
            assistant.Filter=CraftFilter.All;
            Navigate(Catalog.Recipes[name].Job);
            SelectRow(Array.IndexOf(names,name));
        }
        void GoBack(){
            if(!trail.TryPop(out var previous))return;
            assistant.Filter=previous.filter;
            Navigate(previous.scope);
            search.Text=previous.query;
            SelectRow(Array.IndexOf(names,previous.name));
            info=previous.info;
            usesPage=previous.page;
            ScrollRows(previous.first);
        }
        string LinkAt(Point p){
            if(Assist && !assistant.Scanned)return null;
            if(names.Length==0 || p.X<846 || p.X>=1393)return null;
            if(Detail is string part)return UsageAt(p,part);
            if(p.Y<PartY)return null;
            var key=Catalog.Recipes[names[selected]].Parts.Keys.ElementAtOrDefault((p.Y-PartY)/PartH);
            return key;
        }
        Rectangle PlanBox=>new(1230,110+GuideShift,163,36);
        bool Overview=>Assist && Detail==null && !assistant.Planning;
        bool PlannerClick(Point p){
            if(WishTab.Contains(p)){Navigate(Saved);return true;}
            if(MaterialTab.Contains(p)){Navigate(Materials);return true;}
            if(BackBox.Contains(p)){GoBack();return true;}
            if(names.Length==0 || Assist && !assistant.Scanned)return false;
            var name=names[selected];
            var link=LinkAt(p);
            if(link!=null){Inspect(link);return true;}
            if(Detail is string part){
                if(TrackBox.Contains(p))ToggleWish(Pin+part,false);
                else if(TitleBox.Contains(p) && all.Contains(part))OpenPart(part);
                else if(NextBox.Contains(p) && (usesPage+1)*PerPage<Uses(part).Length)usesPage++;
                else if(PrevBox.Contains(p) && usesPage>0)usesPage--;
                else return false;
                Invalidate();
                return true;
            }
            if(Assist && PlanBox.Contains(p)){assistant.Planning=!assistant.Planning;Invalidate();return true;}
            if(Overview)return false;
            var plan=Current(name);
            if(TrackBox.Contains(p)){
                bool remove=RemoveBox.Contains(p) && wishes.TryGetValue(name,out var old) && old!=plan;
                ToggleWish(name,!remove);
                return true;
            }
            if(batch.Max.Contains(p)){SetCrafts(name,batch.Preset);return true;}
            int delta=batch.Plus.Contains(p)?1:batch.Minus.Contains(p)?-1:0;
            if(delta==0)return false;
            SetCrafts(name,plan.Crafts+delta);
            return true;
        }
    }
}
