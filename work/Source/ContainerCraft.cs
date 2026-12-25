// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Drawing.Imaging;
using System.Text.Json;

partial class Loot {
    record Recipe(string Job,int Level,Dictionary<string,int> Parts);
    record CraftBook(Dictionary<string,Recipe> Recipes,Dictionary<string,string[]> Hints,Dictionary<string,string> Rarities);
    static readonly Lazy<CraftBook> book=new(()=>{
        using var stream=Resource("crafting");
        if(stream==null)return new CraftBook(new(),new(),new());
        return JsonSerializer.Deserialize<CraftBook>(stream);
    });
    static CraftBook Catalog=>book.Value;

    partial class PriceLayer {
        static Dictionary<string,string> rarity=>Catalog.Rarities;
        // Only the container panel retains scaled sprites. Other callers borrow one for a single draw.
        readonly record struct SpriteKey(string Name,Size Size);
        readonly Dictionary<SpriteKey,Bitmap> sprites=new(8);
        readonly Queue<SpriteKey> spriteOrder=new(8);
        static unsafe void ApplyMatte(Bitmap sprite){
            var bounds=new Rectangle(Point.Empty,sprite.Size);
            var bits=sprite.LockBits(bounds,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try{
                for(int y=0;y<bounds.Height;y++){
                    byte* p=(byte*)bits.Scan0+y*bits.Stride;
                    for(int x=0;x<bounds.Width;x++,p+=4){
                        int alpha=Math.Max(p[0],Math.Max(p[1],p[2]))*4;
                        if(alpha<255)p[3]=(byte)(alpha*p[3]/255);
                    }
                }
            }finally{sprite.UnlockBits(bits);}
        }
        static Bitmap BuildSprite(SpriteKey key){
            var bytes=PreviewBytes(key.Name);
            if(bytes==null)return null;
            using var stream=new MemoryStream(bytes);
            using var icon=new Bitmap(stream);
            float factor=Math.Min((key.Size.Width-6f)/icon.Width,(key.Size.Height-6f)/icon.Height);
            int w=(int)(factor*icon.Width),h=(int)(factor*icon.Height);
            var sprite=new Bitmap(w,h,PixelFormat.Format32bppArgb);
            try{
                using(var canvas=Graphics.FromImage(sprite)){
                    canvas.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    canvas.PixelOffsetMode=PixelOffsetMode.Half;
                    canvas.DrawImage(icon,new Rectangle(0,0,w,h));
                }
                ApplyMatte(sprite);
                return sprite;
            }catch{sprite.Dispose();throw;}
        }
        Bitmap BorrowSprite(SpriteKey key){
            if(sprites.TryGetValue(key,out var found))return found;
            var sprite=BuildSprite(key);
            if(sprite==null)return null;
            if(sprites.Count==24){
                sprites.Remove(spriteOrder.Dequeue(),out var evicted);
                evicted.Dispose();
            }
            sprites.Add(key,sprite);
            spriteOrder.Enqueue(key);
            return sprite;
        }
        public static void Tile(Graphics g,Rectangle bounds,string name)=>Tile(g,bounds,name,null);
        static void Tile(Graphics g,Rectangle bounds,string name,PriceLayer owner){
            var (color,pips)=rarity.GetValueOrDefault(name) switch {
                "uncommon"=>(0x65b256,1), "rare"=>(0x50c8ef,2),
                "epic"=>(0xcf69e2,3), "legendary"=>(0xec973c,4),
                "artifact"=>(0xe85352,5), _=>(0x968e82,0)
            };
            var tint=Color.FromArgb(255,Color.FromArgb(color));
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.None;
            using var wash=new LinearGradientBrush(bounds,Color.FromArgb(16,16,17),
                Color.FromArgb(tint.R/4+8,tint.G/4+8,tint.B/4+8),90f);
            g.FillRectangle(wash,bounds);
            using var line=new Pen(Color.FromArgb(185,tint));
            g.DrawRectangle(line,bounds.X,bounds.Y,bounds.Width-1,bounds.Height-1);
            var key=new SpriteKey(name,bounds.Size);
            using var temporary=owner==null?BuildSprite(key):null;
            var sprite=owner==null?temporary:owner.BorrowSprite(key);
            if(sprite!=null){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImageUnscaled(sprite,bounds.X+(bounds.Width-sprite.Width)/2,bounds.Y+(bounds.Height-sprite.Height)/2);
            }
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var dot=new SolidBrush(Color.FromArgb(145,Color.White));
            using var baseDot=new SolidBrush(tint);
            for(int i=0;i<pips;i++){
                var spot=new Rectangle(bounds.X+4+i*6,bounds.Y+4,4,4);
                g.FillEllipse(baseDot,spot);
                g.FillEllipse(dot,spot);
            }
            g.Restore(state);
        }

    }
}
