// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;

partial class Loot {
    internal static int CheckSpawnFades(string root){
        FixtureInput.GuardBenchmark();
        int checkedCount=0,failed=0;
        void Check(string id,string got,string expected){
            checkedCount++;
            if(got==expected)return;
            failed++;
            Console.WriteLine($"FAIL {id} expected {expected??"none"}, got {got??"none"}");
        }
        foreach(var (mask,map,x,cols) in new[]{(spawnFarmTitle,Farm,16,140),
            (spawnBridgeTitle,Bridge,4,144),(spawnForestTitle,Forest,4,144),(chateauSpawn,null,4,144)})
        foreach(int shift in new[]{0,79}){
            using var tile=new Bitmap(SpawnArea.Width,SpawnArea.Height+(shift==0?0:ExtraRows));
            foreach(var (level,partialTitle) in new[]{(225,false),(160,false),(60,false),(160,true)}){
                using(var g=Graphics.FromImage(tile))g.Clear(Color.FromArgb(40,40,40));
                for(int i=0;i<cols*9;++i){
                    if((mask[i>>3]&(1<<(i%8)))==0 || (partialTitle && i%cols>=cols/2))continue;
                    tile.SetPixel(x+i%cols*5,13+shift+i/cols*5,Color.FromArgb(level,level,level));
                }
                Check($"{map??"Chateau"} shift={shift} level={level} partial={partialTitle}",
                    SpawnMap(tile),partialTitle || level==60?null:map);
            }
        }
        // Native ultrawide titles, sampled on the normalized grid.
        using(var queue=new Bitmap(QueueArea.Width,QueueArea.Height))
        using(var load=new Bitmap(LoadingArea.Width,LoadingArea.Height))
        using(var spawn=new Bitmap(SpawnArea.Width,SpawnArea.Height)){
            void Paint(Bitmap b,byte[] mask,int x,int y,int cols,int rows,int step){
                for(int i=0;i<cols*rows;i++)
                    if((mask[i>>3]&(1<<(i%8)))!=0)b.SetPixel(x+i%cols*step,y+i/cols*step,Color.White);
            }
            Paint(queue,queue2160,16,17,89,5,3);
            Paint(load,loadingFarmTitle,20,43,108,8,4);
            Paint(spawn,spawnFarmTitle,18,14,140,9,5);
            Check("standard queue",QueueBanner(queue).ToString(),"False");
            Check("standard spawn",EntrySpawnMap(spawn),null);
            queue.Tag=load.Tag=spawn.Tag=new Size(5120,2160);
            Check("wide queue",QueueBanner(queue).ToString(),"True");
            Check("wide map without entering",EntryLoadingMap(load),null);
            Paint(load,entering2160,17,10,66,5,3);
            Check("wide loading",EntryLoadingMap(load),Farm);
            Bitmap OnlyLoading(Rectangle r)=>r==LoadingArea?new Bitmap(load){Tag=load.Tag}:new Bitmap(r.Width,r.Height);
            if(QueueScene(OnlyLoading)!=QueueView.Match ||
                ReadArrival((Size)load.Tag,(r,p)=>OnlyLoading(r))!=new Arrival(ArrivalKind.Loading,Farm))
                throw new Exception("Missed launch must still recognize the loading map");
            Check("wide spawn",EntrySpawnMap(spawn),Farm);
            Paint(spawn,chateauSpawn,4,13,144,9,5);
            Check("wide Chateau overlap",EntrySpawnMap(spawn),null);
        }
        if(root!=null){
            foreach(var (name,kind,map) in new[]{("V26-52500",ArrivalKind.Spawn,Bridge),
                ("V26-42500",ArrivalKind.Loading,Bridge),("V04-7500",ArrivalKind.Spawn,Forest)}){
                using var frame=new Bitmap(Path.Combine(root,name+".png"));
                var result=WindowArrival(frame,false);
                Check(name,result.Kind+" "+result.Map,kind+" "+map);
            }
        }
        Console.WriteLine($"Spawn fade checks {checkedCount-failed}/{checkedCount}");
        return failed==0?SpawnSafety():1;
    }
}
