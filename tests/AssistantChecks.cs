// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    static void CheckAssistant(){
        using var v=new PreviewLauncher();
        var now=DateTimeOffset.UtcNow;
        const string input="Fresh Gunpowder",output="Heavy Ammunition";
        Bid Order(string item,int price,int qty,string side="buy")=>new(item,price,qty,now.AddHours(1),now.AddMinutes(-1),Side:side);
        v.marketSnapshot=new(){
            [input]=new(){Order(input,40,5,"sell"),Order(input,25,2,"sell"),Order(input,50,3),Order(input,1,50,"sell") with{Expires=now},
                Order(input,0,50,"sell"),Order(input,100,30) with{Captured=now.AddMinutes(-16)}},
            [output]=new(){Order(output,280,1),Order(output,500,1)}
        };
        v.storage=new();
        using var a=new CraftAssistant(v,()=>{});
        a.Toggle();
        if(a.Scanned || a.Quote(output,1)!=null)throw new Exception("Absent stash treated as empty");
        v.storage=new Storage{Capacity=80,Seen=DateTime.Now};
        a.Sync();
        if(!a.Ready || a.Apply(new[]{output}).Length!=0 || a.Quote(output,1).Buy!=210)throw new Exception("Empty stash depth");
        v.storage=new Storage{Capacity=80,Used=2,Seen=DateTime.Now,Slots={[1]=new(input,2,2),[2]=new(input,3,2)}};
        a.Sync();
        var q=a.Quote(output,2);
        if(q.Max!=0 || q.Missing!=7 || q.Buy!=250 || q.Materials!=154 || q.Output!=780 || q.Advantage!=376)
            throw new Exception("Depth and opportunity cost "+q);
        if(a.Quote(output,3).Advantage!=null || a.Quote(output,3).Parts[0].Listed!=7)
            throw new Exception("Insufficient supply");
        string[] names={output};
        a.Filter=CraftFilter.Almost;
        if(a.Apply(names).Length!=1)throw new Exception("One short");
        a.Filter=CraftFilter.Profit;
        if(a.Apply(names).Length!=1)throw new Exception("Positive gain");
        v.marketSnapshot=new(){[input]=new(){Order(input,100,50),Order(input,150,30,"sell")}};
        a.Sync();
        a.Filter=CraftFilter.Sell;
        if(a.Apply(names).Length!=1 || a.Quote(output,1).Advantage!=-450)throw new Exception("Better to sell");
        a.Sync(now.AddMinutes(16));
        if(a.Quote(output,1).Buy!=null || a.Quote(output,1).Materials!=10)
            throw new Exception("Stale market remained in an open assistant");
        v.marketSnapshot=new(){[input]=new(){Order(input,100,50),Order(input,150,30,"sell")}};
        a.Sync();
        v.storage=new Storage{Capacity=80,Used=2,Slots={[1]=new(input,5,2)}};
        a.Sync();
        if(a.Quote(output,1).Buy!=null || a.Apply(names).Length!=0)throw new Exception("Partial scan");
        v.storage=new Storage{Capacity=80,Used=1,Slots={[1]=new(input,79,2)},Cached={1}};
        a.Sync();
        a.Filter=CraftFilter.Ready;
        if(!a.Estimated || a.Preset(output)!=13 || a.Apply(names).Length!=1 || a.Quote(output,1).Max!=13 || a.Quote(output,1).Materials!=600)
            throw new Exception("Cached stock limit");
        v.marketSnapshot.Clear();
        a.Sync();
        if(a.Quote(output,1).Materials!=12)throw new Exception("Cleared feed remained in assistant");
        a.Filter=CraftFilter.Almost;
        var lionne=Catalog.Recipes["Lionne"].Parts;
        foreach(int shortTypes in new[]{1,2,3}){
            v.storage=new Storage{Capacity=80};
            foreach(var (part,count) in lionne.Skip(shortTypes))
                v.storage.Slots[++v.storage.Used]=new(part,count,1);
            a.Sync();
            if(a.Apply(new[]{"Lionne"}).Length!=(shortTypes<=2?1:0))
                throw new Exception("Almost there counts missing ingredient types");
        }
        var original=v.storage;
        a.RequestScan();
        if(!v.forceFreshStorage || a.CanRefresh || v.storage!=original || !a.Status.Contains("Scan requested"))
            throw new Exception("Rescan should queue a scan and keep the last snapshot");
        bool prior=setup.MyStash;
        try{
            setup.MyStash=false;
            a.Sync();
            if(a.Scanned || a.Quote(output,1)!=null)throw new Exception("Disabled scan");
        }finally{setup.MyStash=prior;}
        Console.WriteLine("PASS assistant filters, partial and cached stock, market depth, expired offers, vendor fallback and missing supply");
    }

    static void PreviewAssistant(Loot v,string path){
        v.storage=new();
        v.marketSnapshot=new();
        v.ClientSize=new(1250,856);
        v.SelectPage(2);
        var book=v.atlasBook;
        void Save(string file){
            using var frame=new Bitmap(v.ClientSize.Width,v.ClientSize.Height);
            using var g=Graphics.FromImage(frame);
            v.PaintHome(g);
            foreach(Control c in v.Controls){
                if(!c.Visible)continue;
                using var bmp=new Bitmap(c.Width,c.Height);
                c.DrawToBitmap(bmp,c.ClientRectangle);
                g.DrawImageUnscaled(bmp,c.Location);
            }
            frame.Save(Path.Combine(path,file+".png"));
        }
        book.StartAssistant();
        Save("Assistant-empty");
        v.storage=new Storage{Capacity=255,Seen=DateTime.Now};
        book.Sync();
        Save("Ready-none");
        v.storage=new Storage{Capacity=255,Seen=DateTime.Now};
        var now=DateTimeOffset.UtcNow;
        const string name="Lionne";
        foreach(var (part,n) in Catalog.Recipes[name].Parts){
            int units=part=="Pine Oil"?6:n*4;
            int price=(int)ValueOf(part);
            v.storage.Slots[++v.storage.Used]=new(part,units,price);
            v.marketSnapshot[part]=new(){new(part,price+3,10,now.AddHours(2),now,Side:"sell")};
        }
        foreach(var (part,n) in new[]{("Fresh Gunpowder",79),("Polished Firing Pin",41),("Hornbeam",12),
                ("Linseed Oil",16),("Powder Cake",2),("Sturdy Axe Handle",10),("Tempered Trigger Arm",44)})
            v.storage.Slots[++v.storage.Used]=new(part,n,(int)ValueOf(part));
        v.marketSnapshot[name]=new(){new(name,8600,1,now.AddHours(1),now)};
        book.Sync();
        v.SelectPage(0);
        v.SelectPage(2);
        Save("Ready-launcher");
        book.PreviewDeux();
        Save("Deux-launcher");
        v.storage.Slots[++v.storage.Used]=new("Old Gunpowder",96,1);
        v.storage.Cached.Add(1);
        book.ReloadCachedPreview();
        v.ClientSize=new(1527,856);
        Save("Cached-1527");
        v.ClientSize=new(826,572);
        Save("Cached-826");
        v.ClientSize=new(1250,856);
        v.storage.Cached.Clear();
        v.storage.Slots.Remove(v.storage.Used--);
        book.ReloadCachedPreview();
        book.AssistantCase(name);
        Save("Assistant-launcher");
        v.ClientSize=new(826,572);
        Save("Assistant-compact");
        using var f6=new RecipeBook(null,owner:v);
        f6.AssistantCase(path,name);
        Console.WriteLine("PASS assistant launcher and F6 selection, filters, five ingredients and stash refresh");
    }
    sealed partial class AtlasBook {
        public void PreviewDeux()=>SelectItem("Deux");
        public void ReloadCachedPreview(){assistant.Toggle();assistant.Toggle();Reload(false);}
        public void StartAssistant(){
            if(!Assist || assistant.Scanned)throw new Exception("Assistant should open without a scan");
            using var frame=new Bitmap(Width,Height);
            DrawToBitmap(frame,ClientRectangle);
            hits.Single(h=>h.rect==AssistToggle).open();
            if(Assist)throw new Exception("Launcher recipe fallback");
            DrawToBitmap(frame,ClientRectangle);
            hits.Single(h=>h.rect==AssistToggle).open();
            if(!Assist || assistant.Scanned)throw new Exception("Launcher assistant switch");
        }
        public void AssistantCase(string name){
            using var frame=new Bitmap(Width,Height);
            DrawToBitmap(frame,ClientRectangle);
            if(!assistant.Ready || rows.Length!=7 || detail!="Crude Ammunition" || rows.Any(n=>assistant.Quote(n,1).Max==0))
                throw new Exception("Launcher must open on craftable recipes, highest quantity first");
            hits.Single(h=>h.rect==CraftAssistant.Dismiss(Intro)).open();
            if(assistant.HelpVisible)throw new Exception("Dismiss launcher intro");
            DrawToBitmap(frame,ClientRectangle);
            hits.Single(h=>h.rect==HelpBox).open();
            if(!assistant.HelpVisible || !assistant.Hint.Contains("profession"))throw new Exception("Launcher help");
            DrawToBitmap(frame,ClientRectangle);
            hits.Single(h=>h.rect.Contains(Split-60,ListY-15)).open();
            if(detail!="Auster")throw new Exception("Launcher sort by name");
            DrawToBitmap(frame,ClientRectangle);
            hits.Single(h=>h.rect.Contains(Split-60,ListY-15)).open();
            if(detail!="Crude Ammunition")throw new Exception("Launcher sort by stock");
            DrawToBitmap(frame,ClientRectangle);
            if(hits.Any(h=>h.rect==CraftSlider.Max) || OnSlider(CraftSlider.Track.Location))throw new Exception("Hidden launcher controls active");
            hits.Single(h=>h.rect==PlanBox).open();
            DrawToBitmap(frame,ClientRectangle);
            var slider=CraftSlider;
            hits.Single(h=>h.rect==slider.Max).open();
            if(drafts[detail].Crafts!=79 || slider.At(slider.Track.Right)!=79)throw new Exception("Launcher stock preset");
            hits.Single(h=>h.rect==CraftAssistant.Chip(Filters,0)).open();
            if(rows.Length!=recipes.Length)throw new Exception("Clear ready filter");
            OpenAssistant();
            if(!rows.Contains(name))throw new Exception("Launcher ready filter");
            SelectItem(name);
            ScrollList(Math.Max(0,Array.IndexOf(rows,name)-4));
            SetCrafts(name,2);
            DrawToBitmap(frame,ClientRectangle);
            if(hits.Count(h=>h.pin!=null && h.rect.Left==Split+25)!=5)throw new Exception("Assistant links");
        }
    }
    sealed partial class RecipeBook {
        public void AssistantCase(string path,string name){
            if(!Assist || !assistant.Ready || names.Length!=7 || names[0]!="Crude Ammunition")
                throw new Exception("F6 must open on craftable recipes");
            using var frame=new Bitmap(Width,Height);
            DrawToBitmap(frame,ClientRectangle);
            frame.Save(Path.Combine(path,"Ready-F6.png"));
            SelectRow(Array.IndexOf(names,"Deux"));
            DrawToBitmap(frame,ClientRectangle);
            frame.Save(Path.Combine(path,"Deux-F6.png"));
            SelectRow(0);
            ClickAt(CraftAssistant.Dismiss(Intro).Location);
            if(assistant.HelpVisible)throw new Exception("F6 intro dismiss");
            ClickAt(HelpBox.Location);
            if(!assistant.HelpVisible || !assistant.Hint.Contains("profession"))throw new Exception("F6 help");
            DrawToBitmap(frame,ClientRectangle);
            frame.Save(Path.Combine(path,"Help-F6.png"));
            ClickAt(SortBox.Location);
            if(names[0]!="Auster")throw new Exception("F6 sort by name");
            ClickAt(SortBox.Location);
            if(names[0]!="Crude Ammunition")throw new Exception("F6 sort by stock");
            ClickAt(batch.Max.Location);
            if(Current(names[selected]).Crafts!=1)throw new Exception("Hidden F6 controls active");
            ClickAt(PlanBox.Location);
            ClickAt(batch.Max.Location);
            if(Current(names[selected]).Crafts!=79 || batch.At(batch.Track.Right)!=79)throw new Exception("F6 stock preset");
            ClickAt(PlanBox.Location);
            Navigate("Cook");
            if(names.Length!=0)throw new Exception("Unavailable profession");
            DrawToBitmap(frame,ClientRectangle);
            ClickAt(AllBox.Location);
            if(names.Length!=all.Length)throw new Exception("View all recipes");
            ClickAt(AssistToggle.Location);
            if(Assist)throw new Exception("F6 recipe toggle");
            ClickAt(AssistToggle.Location);
            if(!assistant.Ready)throw new Exception("Restore ready filter");
            if(!Assist || !names.Contains(name))throw new Exception("F6 ready filter");
            SelectRow(Array.IndexOf(names,name));
            DrawToBitmap(frame,ClientRectangle);
            frame.Save(Path.Combine(path,"Ready-five.png"));
            ClickAt(PlanBox.Location);
            ClickAt(batch.Plus.Location);
            DrawToBitmap(frame,ClientRectangle);
            frame.Save(Path.Combine(path,"Assistant-F6.png"));
            ClickAt(new Point(910,PartY+5));
            ClickAt(BackBox.Location);
            if(names[selected]!=name || assistant.Filter!=CraftFilter.Ready || Current(name).Crafts!=2)
                throw new Exception("Assistant back link");
            ClickAt(RefreshBox.Location);
            if(assistant.CanRefresh)throw new Exception("F6 rescan");
            DrawToBitmap(frame,ClientRectangle);
            frame.Save(Path.Combine(path,"Rescan-F6.png"));
        }
    }
}
