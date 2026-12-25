// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
    public static void MatchParity(){
        FixtureInput.GuardBenchmark();
        Init();
        var random=new Random(187);
        var all=iconProducts.SelectMany(p=>p.variants).ToArray();
        for(int i=0;i<32;i++){
            var bytes=new byte[400];
            random.NextBytes(bytes);
            var input=i%2==0?Features(bytes):all[random.Next(all.Length)];
            var scores=Batch.Evaluate(input);
            for(int j=0;j<all.Length;j++){
                float sum=0;
                foreach(int k in Batch.Active)sum+=input[k]*all[j][k];
                if(scores[j]!=sum)throw new Exception($"Score {i}, variant {j}");
            }
        }
        Console.WriteLine($"PASS {all.Length*32} scalar score comparisons, {Batch.Width} lanes, {all.Distinct().Count()} distinct arrays");
        int checkedMasks=0;
        foreach(var templates in new[]{digitSets.Single,digitSets.Stacks,digitSets.Money}){
            bool single=templates==digitSets.Single,money=templates==digitSets.Money;
            foreach(var g in templates){
                for(int trial=0;trial<20;trial++){
                    var points=new List<Point>(g.Source);
                    if(trial>0){
                        points.RemoveAt(random.Next(points.Count));
                        points.Add(new Point(random.Next(62),random.Next(30)));
                    }
                    int expected=SlowDigits(points.ToArray(),templates);
                    if(Recognize(points,money,single)!=expected)throw new Exception($"Digit mismatch {g.Value}, trial {trial}");
                    checkedMasks++;
                }
            }
        }
        Console.WriteLine($"PASS {checkedMasks} digit masks against point matching");
        // Swap only in the isolated process. No writes to the user profile.
        var zero=glyphs[100];
        var one=glyphs[101];
        using var started=new ManualResetEventSlim();
        var reader=Task.Run(()=>{
            started.Set();
            for(int i=0;i<10000;i++)
                if(Recognize(zero,true) is not (0 or 1))throw new Exception("Mixed coin templates");
        });
        started.Wait();
        try{
            for(int i=0;i<100;i++){
                (glyphs[100],glyphs[101])=(glyphs[101],glyphs[100]);
                PrepareDigits();
                if(Recognize(zero,true)!=(i%2==0?1:0))throw new Exception("Coin refresh ignored");
            }
        }finally{
            glyphs[100]=zero;glyphs[101]=one;
            PrepareDigits();
            reader.GetAwaiter().GetResult();
        }
        Console.WriteLine("PASS 100 coin template updates during 10000 reads");
    }
}
