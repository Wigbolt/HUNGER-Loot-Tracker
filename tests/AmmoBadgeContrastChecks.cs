// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    // Isolate quantity from icon recognition using catalog features.
    static void CheckAmmoBadgeContrast(){
        var ammo=products.Single(p=>p.name=="Heavy Ammunition");
        var features=ammo.variants[0];
        var scores=Batch.Evaluate(features);
        const int x=64,y=32,u=x+74,v=y+77;
        int wrong=0,unknown=0;
        foreach(int height in new[]{720,900,1440})
        foreach(var (digit,light) in new[]{(1,255),(1,137),(7,255),(7,137),(3,137),(17,255),(17,137),(0,0)}){
            using var tile=new Bitmap(220,160);
            if(height!=1440)tile.Tag=new Size(height*16/9,height);
            var ink=Color.FromArgb(light,light,light);
            if(digit==0){
                var empty=new Reading();
                ReadItems(tile,x,y,10,1,empty,[false],0);
                if(empty.slots.Count!=0 || CartridgeCount(tile,u,v)>0)
                    throw new Exception("Empty cell counted as ammunition");
                continue;
            }
            if(digit<10){
                for(int i=-14;i<=5;i++)
                    for(int j=7;j<=12;j++)tile.SetPixel(u+i,v+j,ink);
            }else foreach(var p in glyphs[1])tile.SetPixel(u+6+p.X,v+4+p.Y,ink);
            foreach(var p in glyphs[digit%10])tile.SetPixel(u+(digit==1?17:14)+p.X,v+4+p.Y,ink);
            if(CartridgeCount(tile,u,v)!=(digit<10?digit:-1))throw new Exception("Cartridge control failed");
            int raid=CheckedCount(ammo,RaidAmount(tile,ammo,u,v));
            var slot=ReadHubItem(tile,x,y,new(x,y,106,106),-1,null,y,default,false,features,scores);
            int stash=slot?.count??-1;
            Console.WriteLine($"Ammo {height}p expected={digit} light={light} raid={raid} stash={stash}");
            if((light==255 || digit<10) && (raid<1 || digit>1 && stash<1))
                throw new Exception("Readable ammunition control missed");
            void Score(int count){
                if(count<1)unknown++;
                else if(count!=digit)wrong++;
            }
            Score(raid);
            Score(stash);
            if(light==137 && digit is >1 and <10){
                // Remove the edge needed by the neighbouring read only.
                for(int j=7;j<=12;j++)tile.SetPixel(u-12,v+j,Color.Black);
                if(CartridgeCount(tile,u,v)!=digit || CartridgeCount(tile,u-1,v)>0)
                    throw new Exception("Invalid occluded cartridge fixture");
                if(RaidAmount(tile,ammo,u,v)>0 ||
                   ReadHubItem(tile,x,y,new(x,y,106,106),-1,null,y,default,false,features,scores)!=null)
                    throw new Exception("Single cartridge read confirmed a quantity");
            }
        }
        Console.WriteLine($"Ammo readings: wrong={wrong}, abstained={unknown}");
        if(wrong!=0)throw new Exception($"Heavy Ammunition quantity mismatches: {wrong}");
    }
}
