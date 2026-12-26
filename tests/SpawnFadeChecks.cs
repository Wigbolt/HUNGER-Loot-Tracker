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
