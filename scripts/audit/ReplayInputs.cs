// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class ReplayInputs
{
    public static void Stage(string folder)
    {
        if(!File.Exists(Path.Combine(folder,"../../tests/PriceReplay.cs")) ||
           File.Exists(Path.Combine(folder,"../../.gitignore")))throw new Exception("Expected staged fixture");
        var expected=new Dictionary<string,int>{
            ["WatchLast"]=1,["CheckClick"]=1,["TickLive"]=2,["Live"]=1,["RefreshTags"]=1,
            ["ReadPrices"]=5,["Loot"]=1,["WndProc"]=1,["GridCursor"]=1,
            ["RefreshTags.clock"]=1,["ReadPrices.clock"]=1
        };
        var edits=new Dictionary<string,string>();
        foreach(string file in Directory.GetFiles(folder,"*.cs")){
            var root=CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
            var replacements=new Dictionary<ExpressionSyntax,string>();
            foreach(var expr in root.DescendantNodes().OfType<ExpressionSyntax>()){
                if(expr is not (MemberAccessExpressionSyntax or InvocationExpressionSyntax))continue;
                var member=expr.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
                if(member?.Parent is not ClassDeclarationSyntax owner)continue;
                string name=member switch {
                    BaseMethodDeclarationSyntax m when m is MethodDeclarationSyntax method=>method.Identifier.Text,
                    ConstructorDeclarationSyntax ctor=>ctor.Identifier.Text,
                    PropertyDeclarationSyntax p=>p.Identifier.Text,
                    _=>""
                };
                if(!expected.ContainsKey(name) || owner.Identifier.Text!=(name=="RefreshTags"?"PriceLayer":"Loot"))continue;
                string key=name;
                string replacement;
                switch(expr.WithoutTrivia().NormalizeWhitespace().ToString()){
                    case "PanelCursor(Cursor.Position)" when name=="GridCursor": replacement="new Point(-500,-500)";break;
                    case "Control.MouseButtons": replacement="FixtureButtons";break;
                    case "Environment.TickCount64" when name is "RefreshTags" or "ReadPrices":
                        key+=".clock";replacement="FixtureClock";break;
                    default:continue;
                }
                expected[key]--;
                replacements.Add(expr,replacement);
            }
            if(replacements.Count!=0)edits[file]=root.ReplaceNodes(replacements.Keys,
                (old,_)=>SyntaxFactory.ParseExpression(replacements[old]).WithTriviaFrom(old)).ToFullString();
        }
        foreach(var entry in expected)
            if(entry.Value!=0)throw new Exception($"Replay input count mismatch {entry.Key} delta={entry.Value}");
        foreach(var edit in edits)File.WriteAllText(edit.Key,edit.Value);
        Console.WriteLine("PASS 13 button reads, 2 clocks and 1 cursor in staged sources");
    }
}
