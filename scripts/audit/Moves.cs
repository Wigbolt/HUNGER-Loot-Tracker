// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class Moves
{
    // Cumulative allowlist. Only direct methods of Loot can move.
    static readonly (string File,string Names)[] Groups = {
        ("Loot.Geometry.cs","DisplayScale ViewLeft ContainerOffset CaptureBounds GridPoint"),
        ("Loot.Catalog.cs","Resource Features Init AverageKey"),
        ("Loot.Reporting.cs","ValueReason ReportMarks")
    };

    static string Tokens(SyntaxNode n) => string.Join("\n",n.DescendantTokens().Select(t=>$"{t.RawKind}:{t.Text}"));
    static IEnumerable<string> Bindings(SemanticModel model, MethodDeclarationSyntax method)
    {
        foreach(var expr in method.DescendantNodes().OfType<ExpressionSyntax>()){
            var info=model.GetSymbolInfo(expr);
            var type=model.GetTypeInfo(expr);
            yield return $"{info.Symbol?.Kind} {info.Symbol} {info.CandidateReason} {type.Type} -> {type.ConvertedType}";
        }
    }

    public static void Check(CSharpCompilation current,string root,int stage)
    {
        var selected=stage==173?new (string File,string Names)[]{
            ("Loot.OverlayActions.cs","SnapAxis HudPosition MoveCounter EndMove ToggleFrame PrepareActions ShowActions LayoutActions RaidClick"),
            ("Loot.OverlayVisibility.cs","SyncOverlay Toggle"),
            ("Loot.Help.cs","BuildHelp GuideWindow OpenLocalFolder"),
            ("Loot.ReportDialogs.cs","DeletePrompt DeleteExpedition PreviewGains"),
        }:stage==171?new (string File,string Names)[]{
            ("Loot.Startup.cs","Main RunSingle"),
            ("Loot.ReportCards.cs","CardText CardMoney RunCard"),
            ("Loot.History.cs","ReadHistory ReadNote RefreshJournal RecoverFinds"),
            ("Loot.Preferences.cs","SaveStyle ShowSettings"),
            ("Loot.Diagnostics.cs","WriteLog BeginLog LogReading"),
            ("Loot.CatalogData.cs","LoadDigits"),
            ("Loot.Formatting.cs","FormatMoney DisplayLabel PartyLabel RunStamp"),
            ("Loot.Dashboard.cs","UpdateOverview BuildHome JournalText Heading"),
            ("Loot.OverlayDrawing.cs","OverlayText DrawMoney"),
        }:Groups.Take(stage).ToArray();
        if(stage!=173 && stage!=171 && (stage<0 || stage>Groups.Length))throw new ArgumentOutOfRangeException(nameof(stage));
        var original=Directory.GetFiles(Path.Combine(root,"work/Source"),"*.cs")
            .Order(StringComparer.Ordinal).Select(p=>CSharpSyntaxTree.ParseText(File.ReadAllText(p),path:Path.GetFileName(p))).ToArray();
        var baseline=current.RemoveAllSyntaxTrees().AddSyntaxTrees(original);
        var errors=baseline.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
        if(errors.Length>0)throw new Exception(errors[0].ToString());
        var files=current.SyntaxTrees.ToDictionary(t=>Path.GetFileName(t.FilePath));
        if(!files.Keys.Order().SequenceEqual(original.Select(t=>t.FilePath).Concat(selected.Select(g=>g.File)).Order()))
            throw new Exception("Unexpected source file set");
        var oldTree=original.Single(t=>t.FilePath=="Loot.cs");
        var model=baseline.GetSemanticModel(oldTree);
        var unit=oldTree.GetCompilationUnitRoot();
        var source=unit.Members.OfType<ClassDeclarationSyntax>().Single(c=>c.Identifier.Text=="Loot");
        var removed=new List<MethodDeclarationSyntax>();
        foreach(var group in selected){
            var tree=files[group.File];
            var dest=tree.GetCompilationUnitRoot();
            var shell=SyntaxFactory.ParseCompilationUnit(unit.Usings.ToFullString()+"partial class Loot {}");
            var target=(ClassDeclarationSyntax)dest.Members.Single();
            if(Tokens(dest.ReplaceNode(target,target.WithMembers(default)))!=Tokens(shell) ||
               dest.DescendantTrivia().Any(t=>t.IsDirective))throw new Exception("Unexpected wrapper "+group.File);
            var names=group.Names.Split(' ');
            if(target.Members.Count!=names.Length)throw new Exception("Unexpected members "+group.File);
            foreach(string name in names){
                var before=source.Members.OfType<MethodDeclarationSyntax>().Single(m=>m.Identifier.Text==name);
                var after=target.Members.OfType<MethodDeclarationSyntax>().Single(m=>m.Identifier.Text==name);
                if(Tokens(before)!=Tokens(after) ||
                   !Bindings(model,before).SequenceEqual(Bindings(current.GetSemanticModel(tree),after)))
                    throw new Exception("Method or binding changed: "+name);
                removed.Add(before);
                Console.WriteLine($"PASS {group.File} {name}");
            }
        }
        foreach(var t in original){
            var expected=t==oldTree?unit.RemoveNodes(removed,SyntaxRemoveOptions.KeepNoTrivia):t.GetRoot();
            var actual=files[t.FilePath].GetRoot();
            if(Tokens(expected)!=Tokens(actual) ||
               !expected.DescendantTrivia().Where(x=>x.IsDirective).Select(x=>x.ToString())
                 .SequenceEqual(actual.DescendantTrivia().Where(x=>x.IsDirective).Select(x=>x.ToString())))
                throw new Exception("Unexpected source change: "+t.FilePath);
        }
        Console.WriteLine($"PASS {removed.Count} moves. Remaining declarations and field order preserved.");
    }
}
