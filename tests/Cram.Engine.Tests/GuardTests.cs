using System.Reflection;
using Cram.Engine;
using Cram.Sandbox;

namespace Cram.Engine.Tests;

// The guard is process-wide, so these run one at a time.
[Collection("guard")]
public class GuardTests
{
    const string Code = """
        public static class Spin
        {
            public static void Forever() { while (true) { } }
            public static void ForeverFor() { for (;;) ; }
            public static int Deep(int n) { return Deep(n + 1) + 1; }
            public static int DeepArrow(int n) => DeepArrow(n + 1) + 1;
            public static int Sum(int[] xs) { var t = 0; foreach (var x in xs) t += x; return t; }
            public static void Nothing() => Sum([1]);
            public static async Task<int> LaterAsync() { await Task.Yield(); return 3; }
            public static async Task DoneAsync() => await Task.Yield();
            public static int Throws() => throw new InvalidOperationException("boom");
        }
        """;

    static Assembly Load()
    {
        var result = new SnippetCompiler().Compile([new SourceFile("Spin.cs", Code)]);
        Assert.True(result.Success, string.Join("\n", result.Errors));
        return new LoadedCode(result.AssemblyBytes!).Assembly;
    }

    static MethodInfo Method(string name) => Load().GetType("Spin")!.GetMethod(name)!;

    static Exception? RunOnThread(Action action)
    {
        Exception? caught = null;
        var t = new Thread(() => { try { action(); } catch (Exception e) { caught = e; } });
        t.Start();
        if (!t.Join(TimeSpan.FromSeconds(10))) throw new TimeoutException("the code was not stopped");
        return caught;
    }

    [Theory]
    [InlineData("Forever")]
    [InlineData("ForeverFor")]
    public void An_endless_loop_stops_when_the_guard_trips(string name)
    {
        var method = Method(name);
        Guard.Reset();
        try
        {
            var stopper = Task.Delay(200).ContinueWith(_ => Guard.Trip());
            var error = RunOnThread(() => method.Invoke(null, null));
            Assert.IsType<CodeTookTooLongException>(error is TargetInvocationException t ? t.InnerException : error);
        }
        finally { Guard.Reset(); }
    }

    [Theory]
    [InlineData("Deep")]
    [InlineData("DeepArrow")]
    public void Runaway_recursion_fails_with_a_message_instead_of_crashing(string name)
    {
        var method = Method(name);
        var error = RunOnThread(() => method.Invoke(null, [0]));
        Assert.IsType<InsufficientExecutionStackException>(error is TargetInvocationException t ? t.InnerException : error);
    }

    [Fact]
    public async Task Ordinary_code_still_works_after_the_rewrite()
    {
        Guard.Reset();
        var spin = Load().GetType("Spin")!;
        Assert.Equal(6, spin.GetMethod("Sum")!.Invoke(null, [new[] { 1, 2, 3 }]));
        spin.GetMethod("Nothing")!.Invoke(null, null);
        Assert.Equal(3, await (Task<int>)spin.GetMethod("LaterAsync")!.Invoke(null, null)!);
        await (Task)spin.GetMethod("DoneAsync")!.Invoke(null, null)!;
        var thrown = Assert.Throws<TargetInvocationException>(() => spin.GetMethod("Throws")!.Invoke(null, null));
        Assert.Equal("boom", thrown.InnerException!.Message);
    }

    [Fact]
    public void A_program_gets_an_entry_point()
    {
        var result = new SnippetCompiler().Compile(
            [new SourceFile("Program.cs", "Console.WriteLine(\"hi\");")],
            new CompileOptions(CodeKind.Program));
        Assert.True(result.Success, string.Join("\n", result.Errors));
        Assert.NotNull(new LoadedCode(result.AssemblyBytes!).Assembly.EntryPoint);
    }

    [Fact]
    public void Errors_in_a_hidden_file_are_named_by_that_file()
    {
        var result = new SnippetCompiler().Compile(
            [new SourceFile("Spin.cs", "public static class A { }")],
            new CompileOptions(HiddenFiles: [new SourceFile("Checks.cs", "class B { void M() { nope(); } }")]));
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.IsError && e.File == "Checks.cs");
    }
}
