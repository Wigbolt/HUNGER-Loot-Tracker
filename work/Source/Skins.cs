// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.Json;

partial class Loot {
    sealed record SkinRow(string Id,string Name,int Price);
    sealed record SkinGroup(string Rarity,byte[] Icon,SkinRow[] Items);
    sealed record SkinSnapshot(string Version,SkinGroup[] Groups);
    static readonly Dictionary<string,SkinGroup> skins=new(StringComparer.Ordinal);
    static Product[] iconProducts;

    // Share three size variants per rarity. The matching table only needs one
    // representative, while price and history lookups need every individual name.
    static void LoadSkins(){
        var templates=new List<Product>(products);
        using var stream=Resource("skins");
        if(stream!=null){
            var snapshot=JsonSerializer.Deserialize<SkinSnapshot>(stream);
            var names=new HashSet<string>(products.ConvertAll(p=>TitleKey(p.name)));
            foreach(var group in snapshot.Groups){
                var variants=new List<float[]>();
                using var buffer=new MemoryStream(group.Icon);
                using var icon=new Bitmap(buffer);
                if(icon.Width!=128 || icon.Height!=128)throw new InvalidDataException("Unexpected skin icon");
                foreach(int size in new[]{16,18,20}){
                    using var tile=new Bitmap(20,20);
                    using(var g=Graphics.FromImage(tile)){
                        g.Clear(Color.FromArgb(26,26,26));
                        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode=PixelOffsetMode.Half;
                        g.DrawImage(icon,(20-size)/2,(20-size)/2,size,size);
                    }
                    var values=new byte[400];
                    for(int i=0;i<400;i++)values[i]=(byte)G(tile,i%20,i/20);
                    variants.Add(Features(values));
                }
                bool first=true;
                foreach(var row in group.Items){
                    if(row.Price<1 || !names.Add(TitleKey(row.Name)))throw new InvalidDataException("Invalid skin "+row.Id);
                    var p=new Product{name=row.Name,price=row.Price,max=1,variants=variants,skin=true};
                    skins.Add(row.Name,group);
                    products.Add(p);
                    if(first){templates.Add(p);first=false;}
                }
            }
        }
        iconProducts=templates.ToArray();
    }

    static byte[] PreviewBytes(string name){
        if(skins.TryGetValue(name,out var skin))return skin.Icon;
        if(!findOffsets.Value.TryGetValue(name,out long offset))return null;
        using var reader=new BinaryReader(Resource("finds"));
        reader.BaseStream.Position=offset;
        return reader.ReadBytes(reader.ReadInt32());
    }
}
