using System.Collections.Immutable;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Cram.Engine;

/// <summary>One file the learner typed: a .razor component or a .cs file.</summary>
public sealed record SourceFile(string Name, string Text);

/// <summary>A compiler error or warning, mapped back to the line the learner typed.</summary>
public sealed record CompileError(string File, int Line, int Column, string Id, string Message, bool IsError);

/// <summary>What is being compiled: a component library, or a program with a Main (top-level statements).</summary>
public enum CodeKind { Components, Program }

/// <summary>
/// How to compile. Hidden files (an exercise's checks) are compiled with the learner's files.
/// Instrument inserts the guard that stops endless loops and runaway recursion. References,
/// when given, replaces the assemblies compiled against (the tests that compile lesson samples
/// against the whole ASP.NET Core framework); RootNamespace is the namespace components get.
/// </summary>
public sealed record CompileOptions(
    CodeKind Kind = CodeKind.Components,
    IReadOnlyList<SourceFile>? HiddenFiles = null,
    bool Instrument = true,
    IReadOnlyList<MetadataReference>? References = null,
    string RootNamespace = SnippetCompiler.RootNamespace);

public sealed record CompileResult(
    bool Success,
    IReadOnlyList<CompileError> Errors,
    byte[]? AssemblyBytes,
    TimeSpan Elapsed);

/// <summary>
/// Compiles Razor components and C# typed by the learner, in memory, with the Razor
/// compiler copied from the .NET SDK (razor-compiler/ beside the app) and Roslyn.
/// </summary>
public sealed class SnippetCompiler
{
    public const string RootNamespace = "UserCode";

    const string Imports = """
        @using System
        @using System.Collections.Generic
        @using System.Linq
        @using System.Net.Http
        @using System.Net.Http.Json
        @using System.Threading.Tasks
        @using Microsoft.AspNetCore.Components
        @using Microsoft.AspNetCore.Components.Forms
        @using Microsoft.AspNetCore.Components.Routing
        @using Microsoft.AspNetCore.Components.Web
        @using Microsoft.AspNetCore.Components.Web.Virtualization
        @using Microsoft.JSInterop
        @using static Microsoft.AspNetCore.Components.Web.RenderMode
        """;

    const string GlobalUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    static readonly Lazy<ImmutableArray<MetadataReference>> References = new(LoadReferences);
    static readonly Lazy<ImmutableArray<ISourceGenerator>> RazorGenerators = new(LoadRazorGenerators);
    static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);
    static int counter;

    /// <summary>Loads the references and the Razor compiler ahead of the first compile.</summary>
    public static void Warm()
    {
        _ = References.Value;
        _ = RazorGenerators.Value;
    }

    public CompileResult Compile(IEnumerable<SourceFile> files) => Compile(files, new CompileOptions());

    public CompileResult Compile(IEnumerable<SourceFile> files, CompileOptions options)
    {
        var clock = Stopwatch.StartNew();
        var root = Path.Combine(AppContext.BaseDirectory, "usercode");
        var all = files.Concat(options.HiddenFiles ?? []).Append(new SourceFile("_Imports.razor", Imports)).ToList();

        var trees = all.Where(f => f.Name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Select(f => CSharpSyntaxTree.ParseText(f.Text, ParseOptions, Path.Combine(root, f.Name), Encoding.UTF8))
            .Append(CSharpSyntaxTree.ParseText(GlobalUsings, ParseOptions, Path.Combine(root, "GlobalUsings.g.cs"), Encoding.UTF8));

        var razorFiles = all.Where(f => f.Name.EndsWith(".razor", StringComparison.OrdinalIgnoreCase))
            .Select(f => new InMemoryText(Path.Combine(root, f.Name), f.Text, f.Name))
            .ToImmutableArray<AdditionalText>();

        var compilation = CSharpCompilation.Create(
            $"UserCode{Interlocked.Increment(ref counter)}",
            trees,
            options.References ?? References.Value,
            new CSharpCompilationOptions(
                options.Kind == CodeKind.Program ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                optimizationLevel: OptimizationLevel.Debug));

        var driver = CSharpGeneratorDriver.Create(
            RazorGenerators.Value, razorFiles, ParseOptions, new Options(root, options.RootNamespace));
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        if (options.Instrument)
        {
            foreach (var tree in output.SyntaxTrees.ToList())
                if (!tree.FilePath.EndsWith("GlobalUsings.g.cs", StringComparison.Ordinal))
                    output = output.ReplaceSyntaxTree(tree, Instrumenter.Apply(tree));
        }

        using var pe = new MemoryStream();
        var emit = output.Emit(pe);

        var errors = generatorDiagnostics.Concat(emit.Diagnostics)
            .Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .Select(ToError)
            .Distinct()
            .OrderByDescending(e => e.IsError).ThenBy(e => e.File).ThenBy(e => e.Line)
            .ToList();

        return new CompileResult(emit.Success, errors, emit.Success ? pe.ToArray() : null, clock.Elapsed);
    }

    static CompileError ToError(Diagnostic d)
    {
        var span = d.Location.GetMappedLineSpan();
        var file = string.IsNullOrEmpty(span.Path) ? "" : Path.GetFileName(span.Path);
        return new CompileError(file, span.StartLinePosition.Line + 1, span.StartLinePosition.Character + 1,
            d.Id, d.GetMessage(), d.Severity == DiagnosticSeverity.Error);
    }

    static ImmutableArray<MetadataReference> LoadReferences()
    {
        // Compile against exactly the assemblies the app itself runs on.
        var paths = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        return paths
            .Where(p =>
            {
                var name = Path.GetFileNameWithoutExtension(p);
                return !name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)
                    && (!name.StartsWith("Cram.", StringComparison.Ordinal) || name == "Cram.Sandbox")
                    && !name.StartsWith("xunit", StringComparison.OrdinalIgnoreCase);
            })
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToImmutableArray();
    }

    static ImmutableArray<ISourceGenerator> LoadRazorGenerators()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "razor-compiler");
        var path = Path.Combine(dir, "Microsoft.CodeAnalysis.Razor.Compiler.dll");
        if (!File.Exists(path))
            throw new FileNotFoundException("The Razor compiler was not found beside the app.", path);
        var reference = new AnalyzerFileReference(path, new GeneratorLoader(dir));
        var generators = reference.GetGenerators(LanguageNames.CSharp);
        if (generators.IsEmpty)
            throw new InvalidOperationException("The Razor compiler file holds no source generator.");
        return generators;
    }

    /// <summary>Loads the Razor compiler and its own helpers; shares Roslyn with the app.</summary>
    sealed class GeneratorLoader(string dir) : AssemblyLoadContext("razor-compiler"), IAnalyzerAssemblyLoader
    {
        public void AddDependencyLocation(string fullPath) { }
        public Assembly LoadFromPath(string fullPath) => LoadFromAssemblyPath(fullPath);

        protected override Assembly? Load(AssemblyName name)
        {
            if (name.Name is null || name.Name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)
                && name.Name != "Microsoft.CodeAnalysis.Razor.Compiler")
                return null; // use the app's Roslyn
            var candidate = Path.Combine(dir, name.Name + ".dll");
            return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null;
        }
    }

    sealed class InMemoryText(string path, string text, string targetPath) : AdditionalText
    {
        readonly SourceText source = SourceText.From(text, Encoding.UTF8);
        public override string Path => path;
        public string TargetPath => targetPath;
        public override SourceText GetText(CancellationToken cancellationToken = default) => source;
    }

    /// <summary>The same settings the .NET SDK passes the Razor compiler in a build.</summary>
    sealed class Options(string root, string rootNamespace) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Dict(new()
        {
            ["build_property.RootNamespace"] = rootNamespace,
            ["build_property.RazorLangVersion"] = "10.0",
            ["build_property.MSBuildProjectDirectory"] = root,
            ["build_property.TargetFramework"] = "net10.0",
        });

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => Dict.Empty;

        public override AnalyzerConfigOptions GetOptions(AdditionalText text) => new Dict(new()
        {
            ["build_metadata.AdditionalFiles.TargetPath"] =
                Convert.ToBase64String(Encoding.UTF8.GetBytes(((InMemoryText)text).TargetPath)),
            ["build_metadata.AdditionalFiles.CssScope"] = "",
        });

        sealed class Dict(Dictionary<string, string> values) : AnalyzerConfigOptions
        {
            public static readonly Dict Empty = new(new());
            public override bool TryGetValue(string key, out string value) =>
                values.TryGetValue(key, out value!);
        }
    }
}
