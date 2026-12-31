// Reports the compile errors in the game's own files, method bodies included.
// "dotnet build" can't: Unity's package sources always have some errors when compiled this way, and after one
// declaration error anywhere the compiler never looks inside methods, so a broken game used to pass.
// Usage: Check <list file>. Each line is a letter and a value: D symbol, R reference dll, S other source, M game source.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

static class Check
{
    static int Main(string[] args)
    {
        var lines = File.ReadAllLines(args[0]).Where(l => l.Length > 1).ToList();
        List<string> All(char kind) => lines.Where(l => l[0] == kind).Select(l => l.Substring(1)).ToList();
        var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: All('D'));
        SyntaxTree Parse(string f) => CSharpSyntaxTree.ParseText(File.ReadAllText(f), options, f, Encoding.UTF8);
        var mine = All('M').Select(Parse).ToList();
        var compilation = CSharpCompilation.Create("check", All('S').Select(Parse).Concat(mine), All('R').Select(r => MetadataReference.CreateFromFile(r)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

        int found = 0;
        foreach (var tree in mine)
            foreach (var d in compilation.GetSemanticModel(tree).GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
            {
                var at = d.Location.GetLineSpan().StartLinePosition;
                Console.WriteLine($"GAME\t{tree.FilePath}\t{at.Line + 1}\t{at.Character + 1}\t{d.Id}: {d.GetMessage()}");
                found++;
            }
        var ours = new HashSet<SyntaxTree>(mine);
        foreach (var d in compilation.GetDeclarationDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && !ours.Contains(d.Location.SourceTree)))
            Console.WriteLine($"NOISE\t{d.Id}: {d.GetMessage()}");
        Console.WriteLine($"DONE\t{found}");
        return 0;
    }
}
