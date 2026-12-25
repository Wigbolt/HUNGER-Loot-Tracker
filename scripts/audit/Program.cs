// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Run from the repository root with resolved MSBuild reference JSON and an output path.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.Json;

if(args.Length==2 && args[0]=="--stage-replay"){ ReplayInputs.Stage(args[1]); return; }
var output = Directory.CreateDirectory(args[1]).FullName;
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var refs = doc.RootElement.GetProperty("Items").GetProperty("ReferencePath").EnumerateArray()
    .Select(x => MetadataReference.CreateFromFile(x.GetProperty("FullPath").GetString()));
var trees = new[]{"work/Source","tests"}.SelectMany(dir => Directory.GetFiles(dir,"*.cs"))
    .Order(StringComparer.Ordinal).Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f),path:f.Replace('\\','/'))).ToArray();
var app = CSharpCompilation.Create("Tracker",trees.Where(t => !t.FilePath.StartsWith("tests/")),refs,
    new CSharpCompilationOptions(OutputKind.WindowsApplication,allowUnsafe:true));
foreach(var error in app.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error))
    throw new Exception(error.ToString());
if(args.Length==4){ Moves.Check(app,args[2],int.Parse(args[3])); return; }
StreamWriter Table(string name,string header){
    var file = new StreamWriter(Path.Combine(output,name+".tsv"));
    file.WriteLine(header);
    return file;
}
using var files=Table("files","file\tlines\tmethods\tfields\tcatches\temptyCatch\tnativeImports\tgeometryConstructors\ttypes");
using var members=Table("members","file\tline\towner\tkind\tmodifiers\tname");
using var edges=Table("references","file\tline\tmethod\ttargetFile\tkind\tsymbol");
using var issues=Table("review","file\tline\tkind\texcerpt");
using var duplicate=Table("similar","file\tline\tmatch\tmatchLine\tkind");
var seen=new Dictionary<string,(string,int)>();
int Line(SyntaxNode n)=>n.GetLocation().GetLineSpan().StartLinePosition.Line+1;
foreach(var tree in trees){
    string file=tree.FilePath;
    var nodes=tree.GetRoot().DescendantNodes().ToArray();
    var methods=nodes.OfType<BaseMethodDeclarationSyntax>().ToArray();
    var fields=nodes.OfType<FieldDeclarationSyntax>().ToArray();
    var catches=nodes.OfType<CatchClauseSyntax>().ToArray();
    var types=nodes.OfType<BaseTypeDeclarationSyntax>().Select(t=>t.Identifier.Text);
    var geometry=nodes.OfType<BaseObjectCreationExpressionSyntax>().Where(x=>
        x is ObjectCreationExpressionSyntax o && o.Type.ToString() is "Point" or "Size" or "Rectangle" ||
        x is ImplicitObjectCreationExpressionSyntax && x.ArgumentList.Arguments.Count>=2);
    files.WriteLine($"{file}\t{tree.GetText().Lines.Count}\t{methods.Length}\t{fields.Sum(f=>f.Declaration.Variables.Count)}\t{catches.Length}\t{catches.Count(c=>!c.Block.Statements.Any())}\t{nodes.OfType<AttributeSyntax>().Count(x=>x.Name.ToString().EndsWith("DllImport"))}\t{geometry.Count()}\t{string.Join(",",types)}");
    foreach(var n in nodes.OfType<MemberDeclarationSyntax>()){
        string owner=string.Join(".",n.Ancestors().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(t=>t.Identifier.Text));
        string name=n switch {
            BaseTypeDeclarationSyntax t=>t.Identifier.Text, MethodDeclarationSyntax m=>m.Identifier.Text,
            ConstructorDeclarationSyntax c=>c.Identifier.Text,PropertyDeclarationSyntax p=>p.Identifier.Text,
            BaseFieldDeclarationSyntax f=>string.Join(",",f.Declaration.Variables.Select(v=>v.Identifier.Text)),
            DelegateDeclarationSyntax d=>d.Identifier.Text, _=>"" };
        if(name.Length>0)members.WriteLine($"{file}\t{Line(n)}\t{owner}\t{n.Kind()}\t{n.Modifiers}\t{name}");
    }
    if(file.StartsWith("tests/"))continue;
    var model=app.GetSemanticModel(tree);
    foreach(var n in nodes.OfType<SimpleNameSyntax>()){
        var sym=model.GetSymbolInfo(n).Symbol;
        var target=sym?.OriginalDefinition.Locations.FirstOrDefault(l=>l.IsInSource)?.SourceTree?.FilePath;
        if(target==null || sym.Kind is SymbolKind.Local or SymbolKind.Parameter)continue;
        string caller=n.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier.Text??"-";
        edges.WriteLine($"{file}\t{Line(n)}\t{caller}\t{target}\t{sym.Kind}\t{sym.ToDisplayString()}");
    }
    foreach(var n in catches.Cast<SyntaxNode>().Concat(geometry).Concat(nodes.OfType<LockStatementSyntax>())){
        var first=n.ToString().Split('\n')[0].Trim().Replace('\t',' ');
        string kind=n is CatchClauseSyntax c && c.Block.Statements.Count==0?"EmptyCatch":n.Kind().ToString();
        issues.WriteLine($"{file}\t{Line(n)}\t{kind}\t{first[..Math.Min(120,first.Length)]}");
    }
    foreach(var body in methods.Select(m=>m.Body).Where(x=>x!=null && x.DescendantTokens().Count()>=35)){
        var key=string.Join(" ",body.DescendantTokens().Select(t=>t.Text));
        if(seen.TryGetValue(key,out var old))duplicate.WriteLine($"{file}\t{Line(body)}\t{old.Item1}\t{old.Item2}\tidentical tokens");
        else seen[key]=(file,Line(body));
    }
}
