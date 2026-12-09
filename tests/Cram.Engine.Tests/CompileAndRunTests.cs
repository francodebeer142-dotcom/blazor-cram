using Bunit;
using Cram.Engine;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace Cram.Engine.Tests;

public class CompileAndRunTests(ITestOutputHelper log)
{
    const string Counter = """
        <h3>Count: @count</h3>
        <button @onclick="Increment">+@Step</button>

        @if (count > 5)
        {
            <p class="many">That's a lot of clicks.</p>
        }

        @code {
            [Parameter] public int Step { get; set; } = 1;
            private int count;
            private void Increment() => count += Step;
        }
        """;

    static CompileResult Compile(params SourceFile[] files) => new SnippetCompiler().Compile(files);

    [Fact]
    public async Task Typed_component_compiles_and_renders_to_html()
    {
        var result = Compile(new SourceFile("Counter.razor", Counter));
        Assert.True(result.Success, string.Join("\n", result.Errors));

        using var code = new LoadedCode(result.AssemblyBytes!);
        var type = code.FindComponent("Counter");
        Assert.NotNull(type);

        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync(type!, ParameterView.Empty)).ToHtmlString());

        Assert.Contains("<h3>Count: 0</h3>", html);
        Assert.Contains("<button>&#x2B;1</button>", html); // the renderer encodes +
    }

    [Fact]
    public void Typed_component_responds_to_clicks_and_parameters()
    {
        var result = Compile(new SourceFile("Counter.razor", Counter));
        Assert.True(result.Success, string.Join("\n", result.Errors));
        using var code = new LoadedCode(result.AssemblyBytes!);
        var type = code.FindComponent("Counter")!;

        using var ctx = new BunitContext();
        var cut = ctx.Render(b =>
        {
            b.OpenComponent(0, type);
            b.AddAttribute(1, "Step", 2);
            b.CloseComponent();
        });

        for (var i = 0; i < 3; i++) cut.Find("button").Click();

        cut.Find("h3").MarkupMatches("<h3>Count: 6</h3>");
        Assert.NotNull(cut.Find("p.many"));
    }

    [Fact]
    public void Mistake_is_reported_on_the_line_the_learner_typed()
    {
        var broken = """
            <h3>@count</h3>
            <button @onclick="Increment">+1</button>

            @code {
                private int count;
                private void Increment() => cuont++;
            }
            """;
        var result = Compile(new SourceFile("Counter.razor", broken));

        Assert.False(result.Success);
        var error = Assert.Single(result.Errors, e => e.IsError);
        Assert.Equal("Counter.razor", error.File);
        Assert.Equal(6, error.Line);
        Assert.Equal("CS0103", error.Id); // the name 'cuont' does not exist
    }

    [Fact]
    public void Newer_razor_syntax_compiles()
    {
        // @bind:after, @bind:get/@bind:set (.NET 7+), render-mode directive (.NET 8+),
        // collection expressions and primary constructors in a code-behind (C# 12+).
        var page = """
            @rendermode InteractiveServer
            <input @bind="query" @bind:after="Search" />
            <input @bind:get="text" @bind:set="SetText" />
            <p>@Svc.Name @results.Count</p>
            @code {
                string query = "";
                string text = "";
                List<string> results = [];
                [Inject] public Greeter Svc { get; set; } = default!;
                Task Search() { results = [query]; return Task.CompletedTask; }
                void SetText(string v) => text = v.Trim();
            }
            """;
        var cs = """
            namespace UserCode;
            public class Greeter(string name = "hi") { public string Name => name; }
            """;
        var result = Compile(new SourceFile("Finder.razor", page), new SourceFile("Greeter.cs", cs));
        Assert.True(result.Success, string.Join("\n", result.Errors));
    }

    [Fact]
    public void Compile_time_is_measured()
    {
        SnippetCompiler.Warm();
        var first = Compile(new SourceFile("Counter.razor", Counter));
        var times = Enumerable.Range(0, 5).Select(_ => Compile(new SourceFile("Counter.razor", Counter)).Elapsed).ToList();
        log.WriteLine($"first compile after warm-up: {first.Elapsed.TotalMilliseconds:F0} ms");
        log.WriteLine($"next five: {string.Join(", ", times.Select(t => $"{t.TotalMilliseconds:F0} ms"))}");
        Assert.True(first.Success);
    }
}
