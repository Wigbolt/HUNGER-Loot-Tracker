// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;

partial class Loot {
    static void CheckCatalogRules(){
        foreach(var name in new[]{"Cloth Armour Plate","Leather Armour Plate","Ceramic Armour Plate",
            "Steel Armour Plate","Damascus Armour Plate","Crude Ampoule","Basic Ampoule",
            "Robust Ampoule","Ambrosia","Empusa's Tonic"}){
            var p=products.Single(x=>x.name==name);
            if(p.max!=5 || QuantityRules.CatalogLimit(name,10)!=10 || CheckedCount(p,6)!=-1)
                throw new Exception("Invalid stack rule "+name);
            using var app=new Loot();
            app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
            foreach(int n in new[]{1,2,3,5,3,1}){
                app.CheckReading("belt",true,0,n*p.price,Array.Empty<Entry>(),TestItem(name,3,n));
                app.CheckReading("box",true,0,n*p.price,new[]{TestItem(name,100,n)});
                app.CheckReading("inventory",true,0,n*p.price,new[]{TestItem(name,1,n)});
                if(n>1)app.CheckReading("split",true,0,n*p.price,new[]{TestItem(name,1,n-1),TestItem(name,100,1)});
                app.CheckReading("drop",true,0,0,Array.Empty<Entry>());
            }
        }
        var recipe=products.Single(p=>p.name=="Artificer Recipe - Cloth Armour Plate");
        var group=sharedArt[recipe];
        if(ResolveTitle(group,recipe.name)!=recipe || ResolveTitle(group,"Cloth Armour Plate")!=null ||
           ResolveTitle(group,"")!=null || ResolveTitle(group,"Gunsmith Recipe - Farsight Drak")!=null)
            throw new Exception("Recipe title isolation");
        var tonic=products.First(p=>p.name=="Physician Recipe - Empusa's Tonic");
        if(ResolveTitle(sharedArt[tonic],tonic.name)!=null)throw new Exception("Ambiguous prices");
        var saffron=products.Single(p=>p.name=="Saffron Flower");
        var striker=products.Single(p=>p.name=="Blackened Striker");
        if(sharedArt.ContainsKey(saffron) || sharedArt.ContainsKey(striker) ||
           striker.price!=530 || striker.max!=10 || saffron.price!=74 || saffron.max!=15 ||
           ResolveTitle(new[]{saffron},"Blackened Striker")!=null ||
           ResolveTitle(new[]{striker,new Product{name=striker.name,price=74,max=15}},striker.name)!=null)
            throw new Exception("Duplicate material label");
        Console.WriteLine("PASS 10 stack rules, transfers, splits, drops and ambiguous title rejection");
        var dir=Environment.GetEnvironmentVariable("LOOT_TITLE_TESTS");
        if(string.IsNullOrEmpty(dir))return;
        int errors=0;
        void Verify(Bitmap tile,string expected){
            var pixels=TitleInk(tile);
            var text=pixels==null?"":Task.Run(()=>ReadTitle(pixels)).GetAwaiter().GetResult();
            Console.WriteLine($"OCR {expected} -> {text}");
            if(TitleKey(text)!=TitleKey(expected))errors++;
        }
        foreach(var (file,x,y,name) in new[]{("23",563,533,"Fresh Gunpowder"),("tall",451,613,"Shiny Buckle"),("hover",107,224,"Machinist Tongs")}){
            using var raw=new Bitmap(Path.Combine(dir,file+".png"));
            using var frame=NormalizeShot(raw);
            using var tile=frame.Clone(TitleRegion(new Rectangle(x,y,106,106)),frame.PixelFormat);
            Verify(tile,name);
        }
        var hints=LoadCraftHints(Path.Combine(dir,"craft-hints.json"));
        if(!hints.TryGetValue("Polished Firing Pin",out var uses) || uses.Length!=4 ||
           !uses.Contains("Cavalier ×4"))throw new Exception("Missing crafting details");
        using(var card=new Bitmap(280,CraftHeight(uses)+PriceLayer.BarHeight)){
            using(var g=Graphics.FromImage(card)){
                PaintCraft(g,uses);
                PriceLayer.ItemBar(g,new Rectangle(0,CraftHeight(uses),280,PriceLayer.BarHeight),584,false,false,17);
            }
            card.Save(Path.Combine(dir,"craft.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        int accepted=0,missed=0,ambiguous=0;
        var examples=new[]{recipe.name,"Artificer Recipe - Copper Twine","Cook Recipe - Naval Rum",
            "Artificer Recipe - Ferrite","Artificer Recipe - Ambergris","Physician Recipe - Ambrosia"};
        foreach(var expected in products.Where(p=>sharedArt.ContainsKey(p))){
            var name=expected.name;
            var slot=new Rectangle(107,224,106,106);
            var region=TitleRegion(slot);
            using var sample=new Bitmap(2560,1440);
            using(var g=Graphics.FromImage(sample)){
                g.Clear(Color.FromArgb(22,21,21));
                using var stream=new MemoryStream(PreviewBytes(name));
                using var icon=new Bitmap(stream);
                g.DrawImage(icon,slot.X+5,slot.Y+5,96,96);
                using var pen=new Pen(Color.Gold,4);
                g.DrawRectangle(pen,slot);
                using var font=GameFace(24);
                g.DrawString(name,font,Brushes.WhiteSmoke,region.X+4,region.Y+3);
            }
            foreach(int width in new[]{2560,2304}){
                using var screen=new Bitmap(width,1440);
                using(var g=Graphics.FromImage(screen))g.DrawImage(sample,0,0,width,width*9/16);
                using var frame=NormalizeShot(screen);
                var candidates=TitleFamily(frame,slot.X,slot.Y);
                using var tile=frame.Clone(region,frame.PixelFormat);
                var ink=TitleInk(tile);
                var text=ink==null || candidates==null?"":Task.Run(()=>RecognizeTitle(ink,candidates)).GetAwaiter().GetResult();
                var product=candidates==null?null:ResolveTitle(candidates,text);
                if(product!=null && (product.name!=name || product.price!=expected.price))errors++;
                else if(product!=null)accepted++;
                else if(products.Any(p=>p.name==name && p.price!=expected.price))ambiguous++;
                else missed++;
                if((examples.Contains(name) && product==null) || !HighlightRim(frame,slot.X,slot.Y))errors++;
                if(product==null || product.name!=name)
                    Console.WriteLine($"Sim {width} {name} -> {text} ({candidates?.Length} candidates, {product?.price}c)");
            }
        }
        Console.WriteLine($"Shared icon OCR: {accepted} correct, {missed} unread, {ambiguous} ambiguous, {errors} errors");
        if(errors>0)throw new Exception("OCR fixtures failed: "+errors);
    }
}
