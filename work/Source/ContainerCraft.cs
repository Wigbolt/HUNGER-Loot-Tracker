// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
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
        static void Tile(Graphics g,Rectangle bounds,string name){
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
            if(findOffsets.Value.TryGetValue(name,out long offset)){
                using var reader=new BinaryReader(Resource("finds"));
                reader.BaseStream.Position=offset;
                using var stream=new MemoryStream(reader.ReadBytes(reader.ReadInt32()));
                using var icon=new Bitmap(stream);
                float factor=Math.Min((bounds.Width-6f)/icon.Width,(bounds.Height-6f)/icon.Height);
                int w=(int)(factor*icon.Width),h=(int)(factor*icon.Height);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                // Some packed icons have an opaque black matte. Blend at tile size, once per card.
                using var sprite=new Bitmap(w,h);
                using(var canvas=Graphics.FromImage(sprite)){
                    canvas.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    canvas.PixelOffsetMode=PixelOffsetMode.Half;
                    canvas.DrawImage(icon,new Rectangle(0,0,w,h));
                }
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    var px=sprite.GetPixel(x,y);
                    int alpha=Math.Min(255,Math.Max(px.R,Math.Max(px.G,px.B))*4);
                    if(alpha<255)sprite.SetPixel(x,y,Color.FromArgb(alpha*px.A/255,px));
                }
                g.DrawImageUnscaled(sprite,bounds.X+(bounds.Width-w)/2,bounds.Y+(bounds.Height-h)/2);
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
