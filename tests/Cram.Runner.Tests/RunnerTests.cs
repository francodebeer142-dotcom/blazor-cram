using System.Diagnostics;
using Cram.Engine;
using Cram.Runner;

namespace Cram.Runner.Tests;

/// <summary>Starts the runner host as a real separate process, as the app does.</summary>
public sealed class RunnerFixture : IDisposable
{
    public RunnerClient Client { get; }

    public RunnerFixture()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "BlazorCram.slnx"))) root = Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar))!;
        var config = AppContext.BaseDirectory.Contains($"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}") ? "Release" : "Debug";
        var dll = Path.Combine(root, "tools", "Cram.RunnerHost", "bin", config, "net10.0", "Cram.RunnerHost.dll");
        Client = new RunnerClient(() => new ProcessStartInfo("dotnet") { ArgumentList = { dll } });
        Client.WarmAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => Client.Dispose();
}

public class RunnerTests(RunnerFixture runner) : IClassFixture<RunnerFixture>
{
    static RunRequest Program(string code, string stdin = "", int timeoutMs = 5000) =>
        new(RunKind.Program, [new SourceFile("Program.cs", code)], Stdin: stdin, TimeoutMs: timeoutMs);

    [Fact]
    public async Task A_program_runs_and_its_output_comes_back()
    {
        var result = await runner.Client.RunAsync(Program("""
            var name = Console.ReadLine();
            for (var i = 1; i <= 3; i++) Console.WriteLine($"{i}: hello {name}");
            """, stdin: "Ana"));
        Assert.Equal(Outcome.Completed, result.Outcome);
        Assert.Equal("1: hello Ana\n2: hello Ana\n3: hello Ana\n", result.Output.Replace("\r\n", "\n"));
    }

    [Fact]
    public async Task An_endless_loop_is_stopped_and_the_next_run_works()
    {
        var clock = Stopwatch.StartNew();
        var stuck = await runner.Client.RunAsync(Program("while (true) { }", timeoutMs: 1500));
        Assert.Equal(Outcome.TimedOut, stuck.Outcome);
        Assert.Contains("1.5 seconds", stuck.Message);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), $"took {clock.Elapsed}");

        var next = await runner.Client.RunAsync(Program("Console.Write(6 * 7);"));
        Assert.Equal(Outcome.Completed, next.Outcome);
        Assert.Equal("42", next.Output);
    }

    [Fact]
    public async Task Runaway_recursion_is_reported_without_crashing()
    {
        var result = await runner.Client.RunAsync(Program("""
            Console.WriteLine(Down(0));
            static int Down(int n) => Down(n + 1) + 1;
            """));
        Assert.Equal(Outcome.Exception, result.Outcome);
        Assert.Contains("recursion", result.Message);
    }

    [Fact]
    public async Task A_crash_is_reported_and_the_next_run_works()
    {
        var crashed = await runner.Client.RunAsync(Program("Environment.FailFast(\"bye\");"));
        Assert.Equal(Outcome.Crashed, crashed.Outcome);

        var next = await runner.Client.RunAsync(Program("Console.Write(\"back\");"));
        Assert.Equal("back", next.Output);
    }

    [Fact]
    public async Task An_exception_is_reported()
    {
        var result = await runner.Client.RunAsync(Program("int[] a = []; Console.Write(a[1]);"));
        Assert.Equal(Outcome.Exception, result.Outcome);
        Assert.StartsWith("IndexOutOfRangeException", result.Message);
    }

    [Fact]
    public async Task Compile_errors_come_back_with_their_lines()
    {
        var result = await runner.Client.RunAsync(Program("Console.WriteLine(\"a\");\nConsole.Writeline(\"b\");"));
        Assert.Equal(Outcome.DidNotCompile, result.Outcome);
        Assert.Contains(result.Errors, e => e.IsError && e.Line == 2 && e.File == "Program.cs");
    }

    [Fact]
    public async Task A_flood_of_output_is_cut_off()
    {
        var result = await runner.Client.RunAsync(Program("for (var i = 0; i < 1_000_000; i++) Console.WriteLine(\"spam spam spam\");"));
        Assert.True(result.OutputTruncated);
        Assert.True(result.Output.Length <= 64 * 1024);
    }

    const string CounterChecks = """
        using Bunit;
        using Cram.Sandbox;

        public class CounterChecks
        {
            [Check("Starts at zero")]
            public void StartsAtZero()
            {
                using var ctx = new BunitContext();
                var cut = ctx.Render<UserCode.Counter>();
                Expect.Text("Count: 0", cut.Find("p").TextContent, "The text");
            }

            [Check("Clicking twice with Step 3 shows Count: 6")]
            public void Steps()
            {
                using var ctx = new BunitContext();
                var cut = ctx.Render<UserCode.Counter>(p => p.Add(c => c.Step, 3));
                cut.Find("button").Click();
                cut.Find("button").Click();
                Expect.Text("Count: 6", cut.Find("p").TextContent, "After two clicks");
            }
        }
        """;

    static RunRequest Checks(string counter) => new(
        RunKind.Checks, [new SourceFile("Counter.razor", counter)], CodeKind.Components,
        [new SourceFile("Checks.cs", CounterChecks)], TimeoutMs: 15000);

    [Fact]
    public async Task Hidden_checks_pass_for_right_code()
    {
        var result = await runner.Client.RunAsync(Checks("""
            <p>Count: @count</p>
            <button @onclick="() => count += Step">+</button>
            @code {
                int count;
                [Parameter] public int Step { get; set; } = 1;
            }
            """));
        Assert.True(result.AllChecksPassed, string.Join("\n", result.Checks.Select(c => $"{c.Description}: {c.Message}")) + result.Message);
        Assert.Equal(2, result.Checks.Count);
    }

    [Fact]
    public async Task Hidden_checks_say_what_is_wrong()
    {
        var result = await runner.Client.RunAsync(Checks("""
            <p>Count: @count</p>
            <button @onclick="() => count++">+</button>
            @code {
                int count;
                [Parameter] public int Step { get; set; } = 1;
            }
            """));
        Assert.Equal(Outcome.Completed, result.Outcome);
        Assert.True(result.Checks[0].Passed);
        Assert.False(result.Checks[1].Passed);
        Assert.Equal("After two clicks: expected \"Count: 6\", got \"Count: 2\".", result.Checks[1].Message);
    }
}
