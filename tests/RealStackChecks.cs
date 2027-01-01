// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot
{
    // Private screenshots and decoded frames. Never use capacity or key uses as units.
    static void CheckRealStacks(string root)
    {
        if(string.IsNullOrEmpty(root))return;
        int errors=0;
        void Check(string name,int[] slots,int[] units,int columns=0){
            using var raw=new Bitmap(Path.Combine(root,name+".png"));
            scale=DisplayScale(raw.Size);
            using var b=NormalizeShot(raw);
            if(scale==1)b.Tag=null;
            bool stash=columns==0;
            int hits=0,miss=0,wrong=0;
            if(stash && raw.Width==2304){
                // The tooltip blocks the scrollbar, so check only visible counters.
                CachePixels(b);
                for(int i=0;i<slots.Length;i++){
                    int cell=slots[i]-1;
                    Score(Amount(b,67+cell%10*112+74,275+cell/10*112+77,false),units[i]);
                }
                Report("visible OCR");
                return;
            }
            var page=stash?new StorageScan().Analyze(b,false):null;
            CachePixels(b);
            Reading bag=null;
            if(!stash)ReadPanel(b,columns,out bag);
            void Score(int result,int expected){
                if(result<1)miss++;
                else if(result!=expected)wrong++;
                else hits++;
            }
            void Report(string stage){
                Console.WriteLine($"{name} {stage}: correct={hits} missed={miss} wrong={wrong}");
                errors+=miss+wrong;
                hits=miss=wrong=0;
            }
            if(!stash && slots.Length==0){
                if(!bag.valid || bag.capacity!=5 || bag.slots.Count!=0)throw new Exception("False inventory stack in "+name);
                Console.WriteLine($"{name}: five empty slots");
                return;
            }
            for(int i=0;i<slots.Length;i++){
                int id=slots[i],n=-1;
                if(stash){
                    if(page!=null && page.Read.TryGetValue(id,out var stock))n=stock.Units;
                }else n=bag.slots.Find(e=>e.slot==id)?.count??-1;
                Score(n,units[i]);
            }
            Report("scanner");
            if(!stash)return;
            var ammo=products.Single(p=>p.name=="Heavy Ammunition");
            // Move the reader, never redraw a digit or rescale a screenshot twice.
            foreach(bool raid in new[]{false,true}){
                foreach(int id in Enumerable.Range(raw.Height==720?41:39,16)){
                    int x=67+(id-1)%10*112+74,y=275+(id-1)/10*112+77;
                    int expected=id==(raw.Height==720?43:53)?7:20;
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                        Score(raid?RaidAmount(b,ammo,x+dx,y+dy):Amount(b,x+dx,y+dy,false),expected);
                }
                Report(raid?"inventory offsets":"OCR offsets");
            }
        }
        float saved=scale;
        try{
            Check("stash720",[9,12,17,18,22,23,25,35,41,42,43,44,55,56,69],[1,1,1,1,1,1,1,1,20,20,7,20,20,20,1]);
            Check("stash1440",[8,11,16,17,21,22,24,34,39,40,52,53,54,67],[1,1,1,1,1,1,1,1,20,20,20,7,20,1]);
            Check("r5",Enumerable.Range(1,14).ToArray(),[1,1,1,1,1,1,5,30,1,8,2,4,8,11],10);
            Check("r6",Enumerable.Range(1,22).ToArray(),[1,1,1,1,1,1,1,1,1,1,1,3,5,30,1,30,1,8,2,4,8,11],10);
            Check("r10",Enumerable.Range(1,9).ToArray(),[1,1,4,1,1,22,1,14,20],10);
            Check("i13-7",[1,2],[1,2],12);
            Check("r12-7",[],[],10);
            Check("r12-15",[],[],10);
            Check("stashTall",[42,43,44,45,46,47,48,51,52,53,54,55,56,57],[20,20,20,20,20,20,20,20,20,7,20,20,20,20]);
        }finally{scale=saved;cachedFrame=null;scanPixels=null;}
        if(errors!=0)throw new Exception($"Real stack checks failed: {errors}");
    }
}
