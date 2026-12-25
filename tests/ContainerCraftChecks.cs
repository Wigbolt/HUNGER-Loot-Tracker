// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

partial class Loot {
    partial class PriceLayer {
        partial class RecipeTarget {
            public void TestClick(float zoom,int i){
                count=7;
                ClientSize=new Size((int)Math.Round(count*Cell*zoom),(int)(74*zoom));
                OnMouseClick(new System.Windows.Forms.MouseEventArgs(
                    System.Windows.Forms.MouseButtons.Left,1,(int)((i+.5)*Cell*zoom),16,0));
            }
        }
        public void CheckHoverDrop(){
            using var frame=new Bitmap(1006,1000);
            var cursor=new Point(490,560);
            shown.Add(new TagPrice{x=451,y=533,width=106,qty=1,product=products.Find(p=>p.name=="Flour")});
            void Rule(int pixels){
                using var g=Graphics.FromImage(frame);
                g.Clear(Color.Black);
                if(pixels>0)g.DrawLine(Pens.White,573,627+pixels,751,627+pixels);
            }
            SetCanvas(new Rectangle(-25000,0,1006,1000));
            Show();
            foreach(int height in new[]{63,91}){
                Rule(0);
                SelectCraft(cursor,true,frame);
                if(dropTo!=0)throw new Exception("Started movement before popup rule");
                Rule(height);
                SelectCraft(cursor,true,frame);
                if(dropTo!=height)throw new Exception("Measured hover target");
                Rule(0);
                if(SelectCraft(cursor,true,frame) || dropTo!=height)throw new Exception("Lost tooltip during fade");
                SelectCraft(Point.Empty,true,frame);
                if(dropTo!=0)throw new Exception("Hover did not collapse");
            }
            SelectCraft(cursor,true,frame);
            pendingSince=Environment.TickCount64-200;
            SelectCraft(cursor,true,frame);
            if(dropTo!=78)throw new Exception("Missing fallback");
            Rule(63);
            if(SelectCraft(cursor,true,frame) || dropTo!=78)throw new Exception("Late reverse movement");
            Rule(251);
            if(!SelectCraft(cursor,true,frame) || dropTo!=251)throw new Exception("Tall tooltip clearance");
            Console.WriteLine("PASS single hover movement for late 63/91 px tooltip borders and fade");
        }
        public void CheckCardCache(){
            var rows=Catalog.Hints["Polished Firing Pin"];
            using(var sprite=new Bitmap(17,17)){
                for(int i=0;i<289;i++)sprite.SetPixel(i%17,i/17,Color.FromArgb(i%256,i%80,i%60,i%40));
                ApplyMatte(sprite);
                for(int i=0;i<289;i++){
                    int a=Math.Min(255,Math.Max(i%80,Math.Max(i%60,i%40))*4);
                    if(sprite.GetPixel(i%17,i/17)!=Color.FromArgb(a*(i%256)/255,i%80,i%60,i%40))
                        throw new Exception("Matte pixel "+i);
                }
            }
            var key=new SpriteKey(Output(rows[0]),new Size(58,51));
            var first=BorrowSprite(key);
            if(first==null || first!=BorrowSprite(key))throw new Exception("Sprite reuse");
            for(int i=0;i<24;i++)BorrowSprite(key with{Size=new Size(60+i,51)});
            if(sprites.Count!=24 || sprites.ContainsKey(key))throw new Exception("Sprite eviction");
            var original=RecipeImage(rows,484,-1,false);
            var active=RecipeImage(rows,484,0,false);
            var detail=RecipeImage(rows,484,0,true);
            if(original==active || active==detail || detail!=RecipeImage(rows,484,0,true) ||
               original!=RecipeImage(rows,484,-1,false) ||
               original==RecipeImage((string[])rows.Clone(),484,-1,false))
                throw new Exception("Recipe cache key");
            for(int i=1;i<=cards.Length;i++)RecipeImage(rows,484+i,-1,false);
            if(cards.Any(c=>c.Image==original))throw new Exception("Recipe eviction");
            static void Released(Bitmap image){
                try{_ = image.Width;}
                catch(ArgumentException){return;}
                throw new Exception("Retained bitmap after eviction or shutdown");
            }
            Released(first);
            Released(original);
            var retained=cards[0].Image;
            var spriteAtClose=sprites.Values.First();
            Dispose();
            Released(retained);
            Released(spriteAtClose);
            if(sprites.Count!=0 || spriteOrder.Count!=0 || cards.Any(c=>c.Image!=null))
                throw new Exception("Card ownership survived disposal");
            Console.WriteLine("PASS bounded recipe bitmap reuse, selection, filter, detail, eviction and disposal");
        }
        public void CheckRecipeTarget(){
            using var hit=new RecipeTarget(this);
            foreach(float zoom in new[]{.75f,.9f,1f}){
                for(int i=0;i<7;i++){
                    hit.TestClick(zoom,i);
                    if(selection!=i)throw new Exception("Wrong recipe click at "+zoom);
                }
            }
            ToggleRecipe(6);
            Console.WriteLine("PASS 21 recipe tile clicks across three scales");
        }
    }
    static void CheckContainerCraft(){
        using(var cache=new PriceLayer())cache.CheckCardCache();
        using(var hoverLayer=new PriceLayer())hoverLayer.CheckHoverDrop();
        string folder=Environment.GetEnvironmentVariable("LOOT_CRAFT_TESTS");
        using(var layer=new PriceLayer{depth=56})
        using(var image=new Bitmap(1006,1000))
        using(var g=Graphics.FromImage(image)){
            var armor=new Product{name="Armor",price=94,max=1};
            layer.shown.Add(new TagPrice{x=227,y=477,width=106,qty=1,product=armor});
            layer.PaintPrices(g);
            if(image.GetPixel(240,565).A==0 || image.GetPixel(250,750).A==0 ||
               image.GetPixel(188,530).A!=0 || image.GetPixel(250,345).A!=0)
                throw new Exception("Two-row armor price or legacy row markers");
            if(!string.IsNullOrEmpty(folder))
                image.Save(Path.Combine(folder,"two-row.png"),System.Drawing.Imaging.ImageFormat.Png);
            layer.shown.Add(new TagPrice{x=227,y=589,width=106,qty=1,product=armor});
            g.Clear(Color.Transparent);
            layer.PaintPrices(g);
            if(image.GetPixel(240,677).A==0 || image.GetPixel(188,642).A!=0)
                throw new Exception("Second row price");
            layer.shown[1].behindTooltip=true;
            g.Clear(Color.Transparent);
            layer.PaintPrices(g);
            if(image.GetPixel(240,677).A!=0 || image.GetPixel(240,565).A==0)
                throw new Exception("Price painted over inspection card");
        }
        int links=0;
        foreach(var pair in craftHints)foreach(string row in pair.Value){
            int split=row.LastIndexOf(" ×",StringComparison.Ordinal);
            if(!Catalog.Recipes.TryGetValue(row.Substring(0,split),out var r) ||
                r.Parts[pair.Key]!=int.Parse(row.Substring(split+2)))throw new Exception("Incorrect ingredient "+row);
            links++;
        }
        if(links==0 && string.IsNullOrEmpty(folder))return;
        if(links!=439 || Catalog.Recipes.Count!=158 || Catalog.Recipes.Values.Select(r=>r.Job).Distinct().Count()!=9)
            throw new Exception("Incomplete crafting catalog");
        Console.WriteLine($"PASS {links} ingredients, 158 recipes, 9 professions");
        if(string.IsNullOrEmpty(folder))return;
        if(File.Exists(Path.Combine(folder,"basket2.png")))CheckBasket(folder);
        using var panel=new PriceLayer();
        string[] names={"Polished Firing Pin","Sharp Screws","Silver Key"};
        for(int i=0;i<names.Length;i++)
            panel.shown.Add(new TagPrice{x=395+i*112,y=533,width=106,qty=1,product=products.Find(p=>p.name==names[i])});
        using var canvas=new Bitmap(850,610);
        void Draw(string name){
            using var g=Graphics.FromImage(canvas);
            g.Clear(Color.FromArgb(22,20,19));
            g.TranslateTransform(-135,-600);
            panel.PaintPrices(g);
            canvas.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        Draw("normal");
        if(!panel.SelectCraft(new Point(430,550),true))throw new Exception("Missing crafting panel");
        Draw("rare");
        if(panel.SelectCraft(new Point(460,560),true))throw new Exception("Flickering crafting panel");
        if(!panel.SelectCraft(new Point(535,550),true))throw new Exception("Material switch");
        Draw("common");
        if(!panel.SelectCraft(new Point(645,550),true))throw new Exception("Non-material kept previous recipes");
        panel.SelectCraft(Point.Empty,true);
        Draw("cleared");
        if(!panel.SelectCraft(new Point(430,550),true) || !panel.SelectCraft(Point.Empty,true) ||
           panel.SelectCraft(new Point(430,550),false))throw new Exception("Leave or disable");
        foreach(var (time,x,name,price) in new[]{(4,563,"Copper in the Sombre Forest Region",27),(7,451,"Farmhands Wanted",9)}){
            using var crop=new Bitmap(Path.Combine(folder,$"m{time}.png"));
            var slot=new Rectangle(x-384,533-414,106,106);
            var family=SharedCandidates(IconFeatures(crop,slot.X,slot.Y,false));
            using var tile=crop.Clone(TitleRegion(slot),crop.PixelFormat);
            var ink=TitleInk(tile);
            var title=Task.Run(()=>RecognizeTitle(ink,family)).GetAwaiter().GetResult();
            var result=ResolveTitle(family,title);
            if(result?.name!=name || result.price!=price)throw new Exception("Incorrect missive "+title);
            Console.WriteLine($"PASS {name} {price}c");
        }
        Console.WriteLine("PASS crafting switch, steady hover, leave and disabled");
        if(File.Exists(Path.Combine(folder,"barrel.png")))CheckBarrel(folder);
        if(File.Exists(Path.Combine(folder,"f16.png")))CheckInventoryTitles(folder);
    }

    static void CheckBasket(string folder){
        using var frame=new Bitmap(2560,1440);
        using var g=Graphics.FromImage(frame);
        using var clean=new Bitmap(Path.Combine(folder,"basket2.png"));
        g.DrawImageUnscaled(clean,0,0);
        var first=Inspect(frame,new());
        var bag=first.Find(t=>t.x==664 && t.y==319 && t.product.name=="Foraging Basket");
        if(bag==null)throw new Exception("Missing reference basket "+trace);
        PriceLayer.ItemBar(g,new Rectangle(668,395,66,25),90,false,false,18);
        bool Basket()=>Inspect(frame,first).Exists(t=>t.x==664 && t.y==319 && t.price==90);
        if(!Basket())throw new Exception("Own price obscured basket "+trace);
        g.DrawImage(clean,new Rectangle(664,319,106,106),new Rectangle(664,431,106,106),GraphicsUnit.Pixel);
        if(Basket())throw new Exception("Empty slot kept price");
        g.DrawImage(clean,new Rectangle(664,319,106,106),new Rectangle(328,319,106,106),GraphicsUnit.Pixel);
        if(Basket())throw new Exception("Replacement kept price");
        Console.WriteLine("PASS basket under price, removal and replacement");
        var path=Path.Combine(folder,"player.raw");
        if(!File.Exists(path))return;
        using var input=File.OpenRead(path);
        using var live=CreateCapture();
        var memory=new ContainerMemory();
        var shown=new System.Collections.Generic.List<TagPrice>();
        int frames=0,stable=0,covered=0,partial=0;
        // 12 fps, 960x680 BGRA crop at (0,240), beginning at 00:00.
        while(input.Position<input.Length){
            for(int y=240;y<920;y++)
                input.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560,960)));
            // Cursor tips measured in the nine frames around 00:18.
            Point? pointer=frames switch{
                214=>new Point(678,376),215 or 216=>new Point(685,376),
                217=>new Point(687,376),218=>new Point(697,374),219=>new Point(740,418),
                _=>null
            };
            var tags=Inspect(live,shown,cursor:pointer);
            shown=memory.Confirm(live,tags,scrollRow,frames*1000L/12);
            if(frames>=132 && frames<240 && shown.Exists(t=>t.x==664 && t.y<=319 &&
                t.product.name=="Foraging Basket" && t.price==90 && !t.behindTooltip))stable++;
            if(shown.Exists(t=>t.behindTooltip))covered++;
            if(scrollRow>395 && shown.Count==0)partial++;
            frames++;
        }
        Console.WriteLine($"Player {frames} frames, basket 11-20s {stable}/108, tooltip {covered}, clipped blanks {partial}");
        if(frames!=321 || stable<103 || covered==0 || partial>0)
            throw new Exception("Player replay regression");
    }

    static void CheckBarrel(string folder){
        using var layer=new PriceLayer();
        string[] names={"Nettlecloth","Thin Gruel","Flour","Foraging Basket"};
        for(int i=0;i<names.Length;i++)
            layer.shown.Add(new TagPrice{x=339+i*112,y=533,width=106,qty=i==2?10:1,
                product=products.Find(p=>p.name==names[i])});
        using var initial=new Bitmap(1006,1440);
        using(var g=Graphics.FromImage(initial))layer.PaintPrices(g);
        layer.shown[3].behindTooltip=true;
        using var sample=new Bitmap(Path.Combine(folder,"barrel.png"));
        if(!layer.SelectCraft(new Point(634,590),true,sample))throw new Exception("No Flour card");
        using var after=new Bitmap(1006,1440);
        using(var g=Graphics.FromImage(after))layer.PaintPrices(g);
        using(var shortView=after.Clone(new Rectangle(306,625,508,540),after.PixelFormat))
            shortView.Save(Path.Combine(folder,"short.png"),System.Drawing.Imaging.ImageFormat.Png);
        foreach(var t in layer.shown){
            if(initial.GetPixel(t.x+15,668).A==0 || after.GetPixel(t.x+15,744).A==0)
                throw new Exception("Lost price column "+t.product.name);
        }
        if(after.GetPixel(616,690).A==0 || after.GetPixel(690,690).A!=0)
            throw new Exception("Incorrect thread or covered tooltip");
        if(layer.SelectCraft(new Point(610,815),true))throw new Exception("Lost hover on way to recipe");
        layer.ToggleRecipe(4);
        using(var g=Graphics.FromImage(after))layer.PaintPrices(g);
        if(!layer.OnRecipe(new Point(560,1030)) || after.GetPixel(626,960).A==0)
            throw new Exception("Missing second thread or ingredients");
        using var crop=after.Clone(new Rectangle(306,625,508,540),after.PixelFormat);
        crop.Save(Path.Combine(folder,"layout.png"),System.Drawing.Imaging.ImageFormat.Png);
        layer.ToggleRecipe(4);
        if(layer.OnRecipe(new Point(560,1030)))throw new Exception("Recipe failed to collapse");
        layer.CheckRecipeTarget();
        layer.shown[3].behindTooltip=false;
        layer.SelectCraft(new Point(721,555),true);
        using(var g=Graphics.FromImage(after)){
            g.Clear(Color.Transparent);
            layer.PaintPrices(g);
        }
        if(after.GetPixel(350,915).A==0 || after.GetPixel(350,744).A!=0)
            throw new Exception("Bag clearance");
        Console.WriteLine("PASS idle, Flour, all prices, second thread, collapse and bag");
        int rendered=0;
        foreach(var pair in craftHints){
            var material=products.Find(p=>p.name==pair.Key);
            if(CraftRows(material)==null){Console.WriteLine("Unavailable "+pair.Key);continue;}
            layer.ClearAll();
            layer.shown.Add(new TagPrice{x=451,y=533,width=106,qty=1,product=material});
            layer.SelectCraft(new Point(512,575),true);
            using var g=Graphics.FromImage(after);
            for(int i=0;i<pair.Value.Length;i++){
                layer.ToggleRecipe(i);
                layer.PaintPrices(g);
                if(!layer.OnRecipe(new Point(550,1010)))throw new Exception("Missing "+pair.Value[i]);
                rendered++;
            }
        }
        if(rendered!=Catalog.Recipes.Values.Sum(r=>r.Parts.Count))throw new Exception("Unreachable recipe links");
        Console.WriteLine($"PASS rendered {rendered} ingredient links");
    }

    static void CheckInventoryTitles(string folder){
        using var app=new Loot();
        using var frame=new Bitmap(2560,1440);
        foreach(bool full in new[]{false,true}){
            app.ForgetTitle();
            int weak=0,shown=0,visible=0;
            var slot=full?new Rectangle(107,224,106,106):new Rectangle(1340,731,106,106);
            var point=new Point(slot.X+60,slot.Y+60);
            for(int i=14;i<=46;i++){
                using var crop=new Bitmap(Path.Combine(folder,$"f{i:00}.png"));
                using(var g=Graphics.FromImage(frame))g.DrawImageUnscaled(crop,slot.X-20,slot.Y-51);
                var probe=new HoverProbe();
                var entry=HighlightedSlot(frame,full,point,null,probe);
                if(entry!=null || !CanProbeTitle(probe))throw new Exception($"Missive gate {i} {probe.reason}");
                bool readable=i<=16 || (i>=21 && i<=28) || (i>=33 && i<=38) || i>=42;
                if(readable && probe.edges<5)weak++;
                var family=TitleFamily(frame,slot.X,slot.Y);
                if(family==null)throw new Exception($"Missive icon {i}");
                using var tile=frame.Clone(TitleRegion(slot),frame.PixelFormat);
                var result=app.VerifyTitle(frame,slot,slot.X,slot.Y,family,TitleInk(tile),10000+i*100);
                if(app.titleWork!=null)app.titleWork.GetAwaiter().GetResult();
                if(!readable && result!=null)throw new Exception($"Stale price {i}");
                if(readable)visible++;
                if(result?.item.name=="Verily, Shake It" && result.item.price==67)shown++;
                else if(readable && i!=14)Console.WriteLine($"Miss {i} {app.titleWork?.Result}");
            }
            Console.WriteLine($"Inventory full={full} weak rim {weak}, verified {shown}/{visible-1} after OCR");
            if(weak==0 || shown!=visible-1)throw new Exception("Inventory hover lost");
        }
    }
}
