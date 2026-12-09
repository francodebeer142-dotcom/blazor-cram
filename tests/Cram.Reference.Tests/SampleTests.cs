using Cram.Content;
using Cram.Engine;
using Microsoft.CodeAnalysis;

namespace Cram.Reference.Tests;

/// <summary>
/// Every lesson's code sample compiles, as written, against ASP.NET Core 10 and the packages
/// the lessons teach. A sample is compiled with its lesson's hidden support code (the types it
/// uses) and the usings a new Blazor Web App project gives every file.
/// </summary>
public class SampleTests
{
    static readonly ContentLibrary Library = new();

    /// <summary>The implicit usings of the Web SDK, plus the app's own namespace.</summary>
    const string ProjectUsings = """
        global using System.Net.Http;
        global using System.Net.Http.Json;
        global using Microsoft.AspNetCore.Builder;
        global using Microsoft.AspNetCore.Hosting;
        global using Microsoft.AspNetCore.Http;
        global using Microsoft.AspNetCore.Routing;
        global using Microsoft.Extensions.Configuration;
        global using Microsoft.Extensions.DependencyInjection;
        global using Microsoft.Extensions.Hosting;
        global using Microsoft.Extensions.Logging;
        global using MyApp;
        """;

    static readonly Lazy<IReadOnlyList<MetadataReference>> Everything = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList());

    public static TheoryData<string> Lessons() => new(Library.Lessons.Select(l => l.Id));

    [Theory]
    [MemberData(nameof(Lessons))]
    public void The_sample_is_whole_named_files(string id)
    {
        var lesson = Library.Lesson(id)!;
        var files = Samples.Split(lesson.Code);
        Assert.NotEmpty(files);
        Assert.All(files, f => Assert.False(string.IsNullOrWhiteSpace(f.Text), $"{f.Name} is empty"));
    }

    [Theory]
    [MemberData(nameof(Lessons))]
    public void The_sample_compiles(string id)
    {
        var lesson = Library.Lesson(id)!;
        if (id == "hybrid") return; // WPF: checked against this app's own window, below.
        var shown = Samples.Split(lesson.Code).Where(f => f.IsCSharp).ToList();
        var support = lesson.Support is null ? [] : Samples.Split(lesson.Support);
        Assert.True(shown.Count > 0, "the sample has no Razor or C# file to compile");

        var program = shown.Concat(support).Any(f => f.Name == "Program.cs");
        var result = new SnippetCompiler().Compile(
            shown.Select(f => new SourceFile(f.Name, f.Text)),
            new CompileOptions(
                program ? CodeKind.Program : CodeKind.Components,
                HiddenFiles: [.. support.Select(f => new SourceFile(f.Name, f.Text)), new SourceFile("ProjectUsings.cs", ProjectUsings)],
                Instrument: false,
                References: Everything.Value,
                RootNamespace: "MyApp"));

        Assert.True(result.Success, string.Join("\n", result.Errors.Where(e => e.IsError).Select(e => e.ToString())));
    }

    /// <summary>
    /// The Blazor Hybrid sample is taken from this app's own window, which the Windows build
    /// compiles: every line of it must still be there.
    /// </summary>
    [Fact]
    public void The_hybrid_sample_is_this_apps_own_code()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "BlazorCram.slnx"))) root = Path.GetDirectoryName(root)!;
        var app = Path.Combine(root, "src", "Cram.App");
        foreach (var file in Samples.Split(Library.Lesson("hybrid")!.Code))
        {
            var source = File.ReadAllLines(Path.Combine(app, file.Name)).Select(l => l.Trim()).ToHashSet();
            Assert.All(file.Text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0),
                line => Assert.Contains(line, source));
        }
    }
}
