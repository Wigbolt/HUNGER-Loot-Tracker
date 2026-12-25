// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

partial class Loot
{
    // Private screenshots stay outside the repository. Read only the original pixels.
    public static int ScreenChecks(string manifest)
    {
        Init();
        int screens=0,correct=0,uncertain=0,removed=0,swaps=0,split=0;
        foreach(string line in File.ReadAllLines(manifest)) {
            if(String.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
            var fields=line.Split('|');
            if(fields.Length!=4) throw new FormatException("Expected image|capacity|coins|container");
            using(var raw=new Bitmap(Path.Combine(Path.GetDirectoryName(manifest),fields[0])))
            using(var b=raw.Size==new Size(2560,1440)?new Bitmap(raw):NormalizeShot(raw)) {
                matches.Clear();
                CachePixels(b);
                try {
                    string label="screen "+(++screens)+" "+raw.Size;
                    int cols=Header(b,88,168)?12:Header(b,1098,674)?10:0;
                    if(cols==0) throw new Exception(label+" missing inventory header");
                    Scan(b,cols);
                    if(!data.valid || data.capacity!=int.Parse(fields[1]) || String.Join(",",data.coins)!=fields[2])
                        throw new Exception(label+" capacity="+data.capacity+" coins="+String.Join(",",data.coins));
                    var tags=cols==10?Inspect(b,new List<TagPrice>()):new List<TagPrice>();
                    string names=String.Join(",",tags.ConvertAll(t=>t.product.name+"*"+t.qty));
                    if(names!=fields[3]) throw new Exception(label+" expected "+fields[3]+" got "+names);
                    // Replace only the in-memory scan buffer. Check that the pointer
                    // cannot resurrect a looted slot or hide a real replacement.
                    foreach(var tag in tags) {
                        var point=new Point(tag.x+85,tag.y+80);
                        var memory=new ContainerMemory();
                        void Prime() {
                            memory.Clear();
                            memory.Confirm(b,tags,scrollRow,0);
                            memory.Confirm(b,tags,scrollRow,80);
                        }
                        void CheckChange() {
                            var current=Inspect(b,tags,null,point);
                            if(memory.Confirm(b,current,scrollRow,160).Exists(t=>t.x==tag.x && t.y==tag.y))
                                throw new Exception(label+" remembered changed slot "+tag.id);
                        }
                        var other=tags.Find(t=>t.width==tag.width && t.product!=tag.product);
                        if(other!=null) {
                            Prime();
                            for(int row=0;row<106;row++) Array.Copy(scanPixels,(other.y+row)*2560+other.x,
                                scanPixels,(tag.y+row)*2560+tag.x,tag.width);
                            if(!Inspect(b,tags,null,point).Exists(t=>t.x==tag.x && t.y==tag.y && t.product==other.product && t.qty==other.qty))
                                throw new Exception(label+" stale replacement "+tag.id);
                            CheckChange();
                            swaps++;
                            CachePixels(b);
                        }
                        if(tag.qty>1) {
                            Prime();
                            for(int row=77;row<100;row++) for(int col=74;col<100;col++)
                                scanPixels[(tag.y+row)*2560+tag.x+col]=Color.Black.ToArgb();
                            foreach(var p in glyphs[1]) scanPixels[(tag.y+81+p.Y)*2560+tag.x+86+p.X]=Color.White.ToArgb();
                            if(!Inspect(b,tags,null,point).Exists(t=>t.x==tag.x && t.y==tag.y && t.product==tag.product && t.qty==1))
                                throw new Exception(label+" stale split stack "+tag.id);
                            CheckChange();
                            split++;
                            CachePixels(b);
                        }
                        Prime();
                        for(int row=3;row<103;row++) for(int col=3;col<tag.width-3;col++)
                            scanPixels[(tag.y+row)*2560+tag.x+col]=Color.Black.ToArgb();
                        if(Inspect(b,tags,null,point).Exists(t=>t.x==tag.x && t.y==tag.y))
                            throw new Exception(label+" stale empty slot "+tag.id);
                        CheckChange();
                        removed++;
                        CachePixels(b);
                    }
                    var saved=new int[32*32];
                    foreach(var tag in tags)
                    foreach(int x in new[]{70,74,78,82,86,90,94})
                    foreach(int y in new[]{65,69,73,77,81,85,89,93,97})
                    foreach(int size in new[]{12,18,24,32}) {
                        var point=new Point(tag.x+x,tag.y+y);
                        for(int dy=0;dy<size;dy++) for(int dx=0;dx<=dy/2;dx++) {
                            int pos=(point.Y+dy)*2560+point.X+dx;
                            saved[dy*32+dx]=scanPixels[pos];
                            scanPixels[pos]=dx==0 || dx==dy/2?Color.Black.ToArgb():Color.White.ToArgb();
                        }
                        var covered=Inspect(b,tags,null,point);
                        for(int dy=0;dy<size;dy++) for(int dx=0;dx<=dy/2;dx++)
                            scanPixels[(point.Y+dy)*2560+point.X+dx]=saved[dy*32+dx];
                        string id=label+" "+tag.id+" cursor="+point+" size="+size;
                        foreach(var current in covered)
                            if(!tags.Exists(t=>t.x==current.x && t.y==current.y && t.product==current.product &&
                                (current.qty<1 || t.qty==current.qty))) throw new Exception(id+" false match "+current.id);
                        if(covered.Exists(t=>t.id==tag.id)) correct++;
                        else uncertain++;
                        var restored=Inspect(b,covered);
                        if(restored.Count!=tags.Count || !tags.TrueForAll(t=>restored.Exists(r=>r.id==t.id)))
                            throw new Exception(id+" did not recover");
                    }
                } finally { cachedFrame=null; matches.Clear(); }
            }
        }
        Console.WriteLine("Screens: {0}, covered exact: {1}, inconclusive: {2}, recovered: {3}",
            screens,correct,uncertain,correct+uncertain);
        Console.WriteLine("Removals: {0}, replacements: {1}, split stacks: {2}",removed,swaps,split);
        return screens==0 || uncertain>0?1:0;
    }
}
