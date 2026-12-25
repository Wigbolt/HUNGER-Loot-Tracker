// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Linq;

partial class Loot {
    static void CheckCraftingReference(){
        var parts=new Dictionary<string,int>{{"A",2},{"B",1}};
        var unknown=CraftingRules.Estimate(parts,3,100,key=>key=="B"?null:10);
        var missingOutput=CraftingRules.Estimate(parts,3,null,_=>10);
        var zero=CraftingRules.Estimate(parts,3,0,_=>10);
        if(unknown.Cost!=null || unknown.Output!=300 || unknown.Difference!=null || unknown.Margin!=null ||
           missingOutput.Cost!=90 || missingOutput.Difference!=null || missingOutput.Margin!=null ||
           zero.Difference!=-90 || zero.Margin!=null || CraftingRules.Amount(10000000,999,999)!=9980010000000L)
            throw new Exception("Unavailable crafting prices or large batches");
        var original=wishes;
        var hidden=setup.Hidden;
        try{
            var expected=new Dictionary<string,int>();
            wishes=new();
            setup.Hidden=new[]{"Gunsmith"};
            foreach(var (name,recipe) in Catalog.Recipes){
                foreach(int batch in new[]{1,3,15,50,999}){
                    long? cost=0,output=ValueOf(name)*batch;
                    foreach(var part in recipe.Parts)cost+=ValueOf(part.Key)*part.Value*batch;
                    var quote=Estimate(name,new Plan(batch));
                    string margin=output>0 && cost.HasValue?
                        (100d*(output.Value-cost.Value)/output.Value).ToString("+0.#;-0.#;0")+"% margin":"Margin unavailable";
                    if(quote.Cost!=cost || quote.Output!=output || quote.Difference!=output-cost ||
                       CraftMargin(quote)!=margin)throw new Exception("Recipe mismatch "+name);
                }
                wishes[name]=new Plan(15);
                if(recipe.Job!="Gunsmith")foreach(var part in recipe.Parts)
                    expected[part.Key]=expected.GetValueOrDefault(part.Key)+part.Value*15;
            }
            if(expected.Count==0)throw new Exception("Missing crafting catalog");
            wishes[Pin+expected.Keys.First()]=new Plan();
            wishes[Pin+"standalone"]=new Plan();
            expected.Add("standalone",1);
            var actual=MaterialTargets();
            if(actual.Count!=expected.Count || expected.Any(p=>actual.GetValueOrDefault(p.Key)!=p.Value))
                throw new Exception("Hidden job, shared materials or pin");
            Console.WriteLine($"PASS RC169 recipe reference {Catalog.Recipes.Count} recipes x 5 batches, margin and wishlist");
        }finally{wishes=original;setup.Hidden=hidden;}
    }
}
