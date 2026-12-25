// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;

partial class Loot {
    partial class PriceLayer {
        public void CheckStashPanel(Entry entry){
            if(CraftRows(entry.item)==null)throw new Exception("Stash recipes missing");
            foreach(int width in new[]{1920,2304,2560}){
                var screen=new Rectangle(0,0,width,width*9/16);
                var bar=new Rectangle(entry.bounds.X*width/2560,entry.bounds.Y*width/2560-28,
                    entry.bounds.Width*width/2560,25);
                float zoom=Math.Max(.75f,width/2560f);
                bar.Width+=(int)Math.Round(RecipeWidth*zoom);
                bar.X=Math.Min(bar.X,screen.Right-bar.Width);
                var button=RecipeHit(bar,zoom);
                if(!screen.Contains(bar) || !bar.Contains(button) || button.Right!=bar.Right ||
                    button.Height!=bar.Height || button.Left<=bar.Left)
                    throw new Exception("Recipe shortcut detached or clipped");
            }
        }
    }
    static void CheckStash(){
        CheckStorageTabs();
        using var app=new Loot();
        using var panel=new PriceLayer();
        var flour=TestItem("Flour",1,10);
        flour.bounds=new Rectangle(67,275,106,106);
        panel.CheckStashPanel(flour);
        if(app.hover.OverShortcut)throw new Exception("Hidden shortcut captured pointer");
        if(!StashCrop(new Point(175,330),106).IsEmpty || StashCrop(new Point(175,330),218).IsEmpty)
            throw new Exception("Stash divider");
        var root=Environment.GetEnvironmentVariable("STASH_SAMPLES");
        if(string.IsNullOrEmpty(root))return;
        int files=0,empty=0,titles=0,read=0;
        foreach(var file in Directory.GetFiles(root,"*.png")){
            using var b=new Bitmap(file);
            using var tabs=b.Clone(new Rectangle(50,201,112,44),b.PixelFormat);
            int w=StashWidth(tabs);
            string name=Path.GetFileName(file);
            int expected=name.StartsWith("Weapon")?218:name.StartsWith("Item")?106:0;
            if(w!=expected || (w!=0 && Header(b,88,168)))throw new Exception("Stash tabs "+name+" "+w);
            if(w==0)continue;
            files++;
            int occupied=w==218?33:name.EndsWith("03.png")?16:90;
            int n=0,found=0,craft=0;
            for(int y=275;y<=1171;y+=112)
            for(int x=67;x<1181;x+=w+6){
                n++;
                var p=new Point(x+53,y+53);
                var crop=StashCrop(p,w);
                using var tile=b.Clone(crop,b.PixelFormat);
                var e=StashRead(tile,crop,p);
                if(name=="ItemInventory-03.png" && n<=4 && skins.Count>0 &&
                    (e!=null || TitleFamily(tile,2,54)?[0].skin!=true))
                    throw new Exception("Skin must wait for inspection "+n);
                string key=name.Substring(name.Length-6,2)+"-"+n;
                var want=(w==218?"W"+n:key) switch {
                    "01-26"=>("Coarse Sand",10), "02-11"=>("Dirty Brocade Dress",10),
                    "02-59"=>("Thyme",20), "03-9"=>("Gold Coin",62),
                    "03-10"=>("Silver Coin",33), "03-11"=>("Copper Coin",90),
                    "W14"=>("Longboy",1), "W33"=>("Club",1), _=>("",0)
                };
                if(want.Item2>0 && (e?.item.name!=want.Item1 || e.count!=want.Item2))
                    throw new Exception($"Stash {key} {want} got {e?.item.name} {e?.count}");
                if(name=="ItemInventory-03.png" && n>=9 && n<=11 &&
                    e.item.UnitPrice*e.count!=(n==9?620000:n==10?3300:90))
                    throw new Exception("Stash coin conversion");
                if(n<=occupied && e==null){
                    var family=app.StashFamily(tile,2,54,w==218);
                    if(family!=null){
                        titles++;
                        var choices=Array.FindAll(family,t=>ResolveTitle(family,t.name)==t);
                        if(choices.Length==0)throw new Exception("No testable title");
                        // These labels are simulated examples, not ground truth from the screenshot.
                        var example=choices[n>=84 && n<=88 && choices.Length>=5?n-84:0];
                        using var line=new Bitmap(TitleWidth,TitleHeight);
                        using(var g=Graphics.FromImage(line)){
                            g.Clear(Color.FromArgb(22,21,21));
                            using var font=GameFace(24);
                            g.DrawString(example.name,font,Brushes.WhiteSmoke,4,3);
                        }
                        var ink=TitleInk(line);
                        var slot=new Rectangle(x,y,w,106);
                        long now=titles*2000;
                        if(ink==null || app.VerifyTitle(tile,slot,2,54,family,ink,now)!=null)
                            throw new Exception("Stash first frame");
                        var result=app.titleWork.GetAwaiter().GetResult();
                        var parsed=app.VerifyTitle(tile,slot,2,54,app.StashFamily(tile,2,54,w==218),ink,now+180);
                        if(parsed!=null && parsed.item!=example)throw new Exception("Stash title mismatch");
                        if(parsed!=null)read++;
                        if(app.VerifyTitle(tile,slot,2,54,family,null,now+280)!=null)
                            throw new Exception("Stale stash title");
                        Console.WriteLine($"OCR stash {key} {example.name} -> {result} accepted={parsed!=null}");
                    }else Console.WriteLine("MISS stash "+name+" "+n);
                }
                if(n>occupied){
                    if(e!=null)throw new Exception("Empty stash "+name+" "+n);
                    empty++;
                }
                if(e==null)continue;
                found++;
                if(CraftRows(e.item)!=null){
                    craft++;
                    panel.CheckStashPanel(e);
                    using(var g=Graphics.FromImage(tile)){
                        using var rim=new Pen(Color.LightGoldenrodYellow,2);
                        g.DrawRectangle(rim,3,55,103,103);
                    }
                    var lit=StashRead(tile,crop,p);
                    if(lit?.item!=e.item)throw new Exception("Highlighted stash "+e.item.name);
                }
                if(n==6 && y==275){
                    foreach(int delta in new[]{1,31,54,104}){
                        var shifted=new Point(p.X,p.Y+delta-47);
                        var area=StashCrop(shifted,w);
                        using var offset=b.Clone(new Rectangle(area.X,area.Y-delta,area.Width,area.Height),b.PixelFormat);
                        var moved=StashRead(offset,area,shifted);
                        if(moved?.item!=e.item || moved.bounds.Top!=e.bounds.Top+delta)throw new Exception("Scrolled stash");
                    }
                }
            }
            Console.WriteLine("stash "+name+" "+found+"/"+occupied+" recipes "+craft);
            // Slot 2 was previously a false positive for a silver reliquary.
            int minimum=w==218?31:occupied==16?(skins.Count>0?8:9):name.EndsWith("01.png")?88:81;
            if(found<minimum || (occupied==90 && craft==0))throw new Exception("Stash coverage dropped");
        }
        if(files!=4 || empty!=86)throw new Exception("Incomplete stash samples");
        if(titles<20 || read<titles-2)throw new Exception("Stash OCR coverage dropped");
        Console.WriteLine($"stash simulated titles {read}/{titles}");
        Console.WriteLine("PASS stash captures and empty slots");
    }
}
