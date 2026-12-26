// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Linq;

partial class Loot {
    static void CheckVariantFeedback(){
        const string name="The Erosion of Conscience";
        var epic=products.Single(p=>p.name==name && p.price==6233);
        var legendary=products.Single(p=>p.name==name && p.price==2111);
        foreach(bool partial in new[]{false,true})
        foreach(var items in new[]{new[]{legendary},new[]{epic},new[]{legendary,epic},new[]{epic,legendary}}){
            using var app=new Loot();
            app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
            app.showGain.Checked=true;
            var bag=items.Select((p,i)=>new Entry{item=p,count=1,slot=i+1,sharedIcon=sharedArt[p]}).ToArray();
            int value=items.Sum(p=>p.price);
            app.CheckReading("pickup",true,0,value,bag);
            if(partial)app.pouchKnown=false;
            // Keep the HUD hidden. Inspect the same source and amount sent to the popup.
            var file=app.logFile=Path.GetTempFileName();
            try{
                app.ConfirmGain();
                app.hubPerf.Drain();
                var log=File.ReadAllText(file);
                bool single=items.Length==1;
                if(single ? !log.Contains($"GAIN SOURCE  {name} +{value}c") : log.Contains("GAIN SOURCE  "+name))
                    throw new Exception($"Incorrect variant gain {value}, partial={partial}: {log}");
                app.CheckReading("drop",true,0,0,Array.Empty<Entry>());
                int wrong=value==6233 ? 2111 : 6233*items.Length;
                if(app.LossSource(value)!=(single?name:null) || app.LossSource(wrong)!=null)
                    throw new Exception($"Incorrect variant loss {value}, partial={partial}");
            }finally{
                app.logFile=null;
                app.hubPerf.Drain();
                File.Delete(file);
            }
        }
        Console.WriteLine("PASS epic, legendary and mixed missive feedback on complete and partial scans");
    }
    public static int CheckTitleLoot(string root){
        Init();
        CheckVariantFeedback();
        using var app=new Loot();
        var item=products.Single(p=>p.name=="Grotesquerie - Dreg");
        var group=sharedArt[item];
        var slot=new Rectangle(451,533,106,106);
        using var sample=new Bitmap(Path.Combine(root,"hover.png"));
        using var title=sample.Clone(TitleRegion(slot),sample.PixelFormat);
        var ink=TitleInk(title);
        if(TitleFamily(sample,451,533)!=group || ink==null)throw new Exception("Missive icon");
        app.VerifyTitle(sample,slot,451,533,group,ink,10000);
        app.titleWork.GetAwaiter().GetResult();
        var hit=app.VerifyTitle(sample,slot,451,533,group,ink,10300);
        if(hit?.item!=item || item.price!=55)throw new Exception("Missive OCR");
        app.showGain.Checked=false;
        app.CheckReading("start",true,0,0,Array.Empty<Entry>(),TestItem("Pricker",1,1),TestItem("Silver Pocket",9,1));
        void Frame(string file){
            using var b=new Bitmap(Path.Combine(root,file+".png"));
            CachePixels(b);
            for(int i=0;i<5;i++)app.Live(b);
            Console.WriteLine($"{file} loot={app.loot} confirmed={app.confirmedLoot} items={app.CountOf(item.name)} unknown={app.missing}");
        }
        app.savedBox=TestItem("Sturdy Axe Handle",100,3);
        Frame("before");
        long before=app.loot;
        if(before!=2041)throw new Exception("Starting value");
        app.RememberTitleLoot(hit,true);
        Frame("hover");
        if(app.loot!=before)throw new Exception("Credited just hovering");
        foreach(var file in new[]{"pickup1","bag","inspect","side","bag","finish1"}){
            Frame(file);
            if(app.CountOf(item.name)!=1 || app.missing!=0 || app.confirmedLoot!=app.loot ||
                app.loot!=before+55+(file=="finish1"?300:0))
                throw new Exception("Missive value "+file);
        }
        Frame("bag");
        Frame("before");
        if(app.CountOf(item.name)!=0 || app.loot!=before)throw new Exception("Retained removed item");
        app.inContainer=true;
        app.RememberTitleLoot(hit,true);
        app.EndContainer();
        Frame("bag");
        if(app.loot!=2096)throw new Exception("Fast close followed by Tab");
        Frame("before");
        Frame("pickup1");
        if(app.CountOf(item.name)!=0 || app.loot!=before)throw new Exception("Reused old title");
        using var inventory=new Bitmap(Path.Combine(root,"inspect.png"));
        var own=new Rectangle(667,224,106,106);
        using var inspect=inventory.Clone(TitleRegion(own),inventory.PixelFormat);
        var ownInk=TitleInk(inspect);
        app.VerifyTitle(inventory,own,667,224,group,ownInk,12000);
        app.titleWork.GetAwaiter().GetResult();
        var direct=app.VerifyTitle(inventory,own,667,224,group,ownInk,12300);
        if(direct?.item!=item)throw new Exception("Inventory OCR");
        app.RememberTitleLoot(direct,false);
        Frame("bag");
        if(app.loot!=2096)throw new Exception("Late inventory identification");
        // RC177: a title was read on an obscured Tab grid and the next
        // accepted view was the bag beside the container, at different coordinates.
        Frame("before");
        Frame("bag");
        if(app.CountOf(item.name)!=0)throw new Exception("Stale title before layout change");
        app.RememberTitleLoot(direct,false);
        Frame("pickup1");
        if(app.CountOf(item.name)!=1 || app.loot!=2096)
            throw new Exception("Verified inventory title lost on transition to container");
        Console.WriteLine("PASS verified inventory title across Tab to container");
        using var taken=new Bitmap(Path.Combine(root,"pickup1.png"));
        var dest=new Rectangle(1676,731,106,106);
        var previous=new Reading();
        var next=new Reading();
        next.slots.Add(new Entry{slot=6,bounds=dest});
        next.slots.Add(new Entry{slot=7,bounds=dest});
        app.RememberTitleLoot(hit,true);
        if(app.ResolveTitleLoot(taken,previous,next) || next.slots.Any(e=>e.item!=null))
            throw new Exception("Guessed between two new envelopes");
        next.slots.RemoveAt(1);
        app.pendingTitleLoot=app.pendingTitleLoot with {Seen=Environment.TickCount64-9000};
        if(app.ResolveTitleLoot(taken,previous,next))throw new Exception("Expired receipt");
        app.startingIcons.Add(group);
        app.RememberTitleLoot(direct,false);
        next.slots[0].bounds=own;
        if(app.ResolveTitleLoot(inventory,previous,next))throw new Exception("Priced a starting envelope as loot");
        Console.WriteLine("PASS container to bag, inventory identification, removal, duplicates, expiry and baseline");
        return 0;
    }
}
