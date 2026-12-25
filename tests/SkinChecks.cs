// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;

partial class Loot {
    public static int CheckSkins(string root){
        Init();
        var rows=products.Where(p=>p.skin).ToArray();
        Console.WriteLine($"Skin count {rows.Length}, groups {iconProducts.Count(p=>p.skin)}");
        if(rows.Length!=89 || iconProducts.Count(p=>p.skin)!=4)throw new Exception("Skin snapshot");
        foreach(var p in rows){
            if(ResolveTitle(sharedArt[p],p.name)!=p || p.max!=1 || p.price<1 ||
                ResolveTitle(sharedArt[p],p.name.Split(" - ")[1])!=null)throw new Exception(p.name);
        }
        foreach(var width in new[]{2560,2304}){
            int real=0,other=0;
            foreach(var file in Directory.GetFiles(root,"*.png")){
                using var raw=new Bitmap(file);
                using var b=SkinFrame(raw,width);
                var stash=Path.GetFileName(file).Contains("Inventory");
                for(int j=0;j<(stash?90:53);j++){
                    int x=(stash?67:107)+j%(stash?10:12)*112,y=(stash?275:224)+j/(stash?10:12)*112;
                    string types=Path.GetFileName(file) switch{
                        "04-Mix.png"=>"ERERERUERUEUUUU".PadLeft(53),
                        "05-Mix.png"=>"UUEUURUUUUUUEERUE",
                        "ItemInventory-03.png"=>"EREU",_=>""};
                    var family=TitleFamily(b,x,y);
                    var expect=j<types.Length?types[j]:' ';
                    if(expect==' '){
                        if(family?[0].skin==true)throw new Exception("False skin "+file+" "+(j+1));
                        other++;continue;
                    }
                    if(family==null || !family[0].skin || char.ToUpperInvariant(skins[family[0].name].Rarity[0])!=expect ||
                        Match(b,x,y)!=null)throw new Exception($"Skin group {file} {j+1} {expect} {family?[0].name}");
                    real++;
                }
            }
            Console.WriteLine($"PASS {width} {real} skin icons, {other} non-skin positions");
            if(real!=36)throw new Exception("Incomplete screenshot set");
            int ok=0;
            foreach(var p in rows){
                var slot=new Rectangle(451,533,106,106);
                var r=TitleRegion(slot);
                using var raw=new Bitmap(2560,1440);
                using(var g=Graphics.FromImage(raw)){
                    g.Clear(Color.FromArgb(22,21,21));
                    using var stream=new MemoryStream(PreviewBytes(p.name));
                    using var icon=new Bitmap(stream);
                    g.DrawImage(icon,slot.X+5,slot.Y+5,96,96);
                    using var pen=new Pen(Color.Gold,4);
                    g.DrawRectangle(pen,slot);
                    using var font=GameFace(24);
                    g.DrawString(p.name,font,Brushes.WhiteSmoke,r.X+4,r.Y+3);
                }
                using var b=SkinFrame(raw,width);
                var family=TitleFamily(b,slot.X,slot.Y);
                if(family!=sharedArt[p] || Match(b,slot.X,slot.Y,container:true)!=null)
                    throw new Exception("Unexpected simulated icon "+p.name);
                using var line=b.Clone(r,b.PixelFormat);
                var ink=TitleInk(line);
                var text=ink==null?"":Task.Run(()=>RecognizeTitle(ink,family)).GetAwaiter().GetResult();
                var result=ResolveTitle(family,text);
                if(result!=null && result!=p)throw new Exception("Wrong price "+p.name);
                if(result==null)Console.WriteLine($"MISS {width} {p.name} -> {text}");
                else ok++;
                if(p.name=="Noble - Halberd")CheckSkinPickup(b,slot,family,ink,p);
            }
            Console.WriteLine($"OCR {width} {ok}/{rows.Length}");
            if(ok!=rows.Length)throw new Exception("Skin title coverage");
        }
        return 0;
    }
    static void CheckSkinPickup(Bitmap frame,Rectangle slot,Product[] family,byte[] ink,Product p){
        using var app=new Loot();
        app.showGain.Checked=false;
        app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
        app.VerifyTitle(frame,slot,slot.X,slot.Y,family,ink,10000);
        app.titleWork.GetAwaiter().GetResult();
        var hit=app.VerifyTitle(frame,slot,slot.X,slot.Y,family,ink,10300);
        if(hit?.item!=p || p.price!=275000)throw new Exception("Skin price");
        app.RememberTitleLoot(hit,true);
        if(app.loot!=0 || app.pendingTitleLoot==null)throw new Exception("Inspection");
        var dest=new Rectangle(1116,731,106,106);
        using var bag=new Bitmap(2560,1440);
        using(var g=Graphics.FromImage(bag)){
            g.DrawImage(frame,dest,slot,GraphicsUnit.Pixel);
            if(!FindIcon(g,p.name,50))throw new Exception("Preview");
        }
        var previous=new Reading();
        for(int i=0;i<2;i++){
            var current=new Reading{valid=true,full=i>0};
            current.slots.Add(new Entry{slot=1,count=1,bounds=dest});
            if(app.ResolveTitleLoot(bag,previous,current)!=(i==0) || current.slots[0].item!=p)
                throw new Exception("Skin transfer");
            app.pendingTitleLoot=null;
            app.CheckReading("skin",current.full,0,275000,current.slots.ToArray());
            previous=current;
        }
        app.CheckReading("removed",true,0,0,Array.Empty<Entry>());
        Console.WriteLine("PASS skin pickup, repeat and removal");
    }
    static Bitmap SkinFrame(Bitmap raw,int width){
        if(width==2560)return new Bitmap(raw);
        using var scaled=new Bitmap(width,1440);
        using(var g=Graphics.FromImage(scaled))g.DrawImage(raw,0,0,width,width*9/16);
        return NormalizeShot(scaled);
    }
}
