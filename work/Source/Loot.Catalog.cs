// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;

partial class Loot
{
    static Stream Resource(string name)
    {
        var stream=typeof(Loot).Assembly.GetManifestResourceStream(name);
        if(name=="catalog"&&stream!=null){
            using var zip=new System.IO.Compression.BrotliStream(stream,System.IO.Compression.CompressionMode.Decompress);
            var data=new MemoryStream();
            zip.CopyTo(data);
            data.Position=0;
            return data;
        }
        return stream!=null && name is "crafting" or "skins"
            ?new System.IO.Compression.BrotliStream(stream,System.IO.Compression.CompressionMode.Decompress):stream;
    }
    static float[] Features(byte[] v)
    {
        float[] a = new float[400];
        float sum = 0;
        int n = 0;
        for (int i = 0; i < 400; i++)
        {
            int x = i % 20, y = i / 20;
            if (x < 1 || x > 18 || y < 1 || y > 18 || ((x < 6 || x > 13) && (y < 6 || y > 13)))
                continue;
            sum += v[i];
            n++;
        }
        float norm = 0;
        for (int i = 0; i < 400; i++)
        {
            int x = i % 20, y = i / 20;
            if (x < 1 || x > 18 || y < 1 || y > 18 || ((x < 6 || x > 13) && (y < 6 || y > 13)))
                continue;
            a[i] = v[i] - sum / n;
            norm += a[i] * a[i];
        }
        norm = (float)Math.Sqrt(norm + 1);
        for (int i = 0; i < 400; i++)
            a[i] /= norm;
        return a;
    }
    // Only the artwork is shared. Products, prices and ambiguous title rules
    // remain independent, including for different items using the same icon.
    sealed class ArtworkComparer:IEqualityComparer<byte[]> {
        public bool Equals(byte[] a,byte[] b)=>a.AsSpan().SequenceEqual(b);
        public int GetHashCode(byte[] data){
            var hash=new HashCode();
            hash.AddBytes(data);
            return hash.ToHashCode();
        }
    }
    static void Init()
    {
        LoadEyes();
        using (var r = new BinaryReader(Resource("catalog")))
        {
            var artwork=new Dictionary<byte[],float[]>(new ArtworkComparer());
            while (r.BaseStream.Position < r.BaseStream.Length)
            {
                int len = r.ReadInt32();
                var p = new Product { price = r.ReadInt32(), max = r.ReadInt32(),
                                      name = System.Text.Encoding.UTF8.GetString(r.ReadBytes(len)) };
                for (int s = 0; s < 3; s++){
                    var pixels=r.ReadBytes(400);
                    if(!artwork.TryGetValue(pixels,out var features))
                        artwork.Add(pixels,features=Features(pixels));
                    p.variants.Add(features);
                }
                p.max=QuantityRules.CatalogLimit(p.name,p.max);
                products.Add(p);
            }
        }
        // Build 52195 lists the Saffron artwork again under the Striker name.
        // Ignore only that exact duplicate when both canonical records are present.
        var flower=products.Find(p=>p.name=="Saffron Flower" && p.price==74 && p.max==15);
        if(flower!=null && products.Exists(p=>p.name=="Blackened Striker" && p.price==530 && p.max==10))
            products.RemoveAll(p=>p.name=="Blackened Striker" && p.price==74 && p.max==15 &&
                p.variants[0].AsSpan().SequenceEqual(flower.variants[0]) &&
                p.variants[1].AsSpan().SequenceEqual(flower.variants[1]) &&
                p.variants[2].AsSpan().SequenceEqual(flower.variants[2]));
        LoadSkins();
        IndexArt();
        averageCatalogKey=BuildAverageKey();
        using (var r = new BinaryReader(Resource("digits")))
        {
            while (r.BaseStream.Position < r.BaseStream.Length)
            {
                int id = r.ReadByte(), n = r.ReadByte();
                var pts = new List<Point>();
                glyphs[id] = pts;
                for (int i = 0; i < n; i++)
                    pts.Add(new Point(r.ReadByte(), r.ReadByte()));
            }
        }
        glyphs[0] = glyphs[30].FindAll(p => p.X >= 12).ConvertAll(p => new Point(p.X - 12, p.Y));
        PrepareDigits();
    }
    static Product averageCatalogKey;
    static Product AverageKey()=>averageCatalogKey;
    static Product BuildAverageKey()
    {
        int sum = 0, count = 0;
        foreach (var p in products)
            if (EpicKeys.Contains(p.name))
            {
                sum += p.price;
                count++;
            }
        return count == EpicKeys.Count
                   ? new Product { name = KeyLabel, price = (int)Math.Round((double)sum / count), max = 1 }
                   : null;
    }
}
