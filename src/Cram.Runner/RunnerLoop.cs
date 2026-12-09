using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Cram.Engine;
using Cram.Sandbox;

namespace Cram.Runner;

/// <summary>
/// The runner process's main loop: reads one request per line, compiles it, says so,
/// runs it, and writes the result. Learner code runs here, not in the app, so a run that
/// never ends or crashes takes down only this process, which the app then replaces.
/// </summary>
public static class RunnerLoop
{
    const int OutputLimit = 64 * 1024;

    public static void Run(TextReader input, TextWriter protocol)
    {
        protocol.WriteLine(JsonSerializer.Serialize(new RunnerMessage("ready"), Wire.Json));
        protocol.Flush();
        while (input.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var request = JsonSerializer.Deserialize<RunRequest>(line, Wire.Json)!;
            foreach (var message in Handle(request))
            {
                protocol.WriteLine(JsonSerializer.Serialize(message, Wire.Json));
                protocol.Flush();
            }
        }
    }

    static IEnumerable<RunnerMessage> Handle(RunRequest request)
    {
        if (request.Run == RunKind.Warm)
        {
            SnippetCompiler.Warm();
            yield return new RunnerMessage("compiled", CompiledOk: true);
            yield return new RunnerMessage("result", RunResult.Failed(Outcome.Completed, "warm"));
            yield break;
        }

        var kind = request.Run == RunKind.Program ? CodeKind.Program : request.Kind;
        var compiled = new SnippetCompiler().Compile(request.Files, new CompileOptions(kind, request.HiddenFiles));
        var compileMs = compiled.Elapsed.TotalMilliseconds;
        yield return new RunnerMessage("compiled", CompiledOk: compiled.Success);

        if (!compiled.Success)
        {
            yield return new RunnerMessage("result",
                RunResult.Failed(Outcome.DidNotCompile, "Your code did not compile.", compiled.Errors, compileMs));
            yield break;
        }

        yield return new RunnerMessage("result", Execute(request, kind, compiled, compileMs));
    }

    static RunResult Execute(RunRequest request, CodeKind kind, CompileResult compiled, double compileMs)
    {
        var clock = Stopwatch.StartNew();
        var output = new BoundedWriter(OutputLimit);
        var (oldOut, oldErr, oldIn) = (Console.Out, Console.Error, Console.In);
        Console.SetOut(output);
        Console.SetError(output);
        Console.SetIn(new StringReader(request.Stdin));
        using var code = new LoadedCode(compiled.AssemblyBytes!);
        try
        {
            string? failure = null;
            if (kind == CodeKind.Program)
            {
                failure = RunProgram(code.Assembly);
                ProgramRun.Output = output.ToString();
            }

            var checks = request.Run == RunKind.Checks ? RunChecks(code.Assembly) : [];
            return new RunResult(
                failure is null ? Outcome.Completed : Outcome.Exception,
                compiled.Errors, output.ToString(), output.Truncated, checks, failure, compileMs, clock.Elapsed.TotalMilliseconds);
        }
        finally
        {
            Console.SetOut(oldOut);
            Console.SetError(oldErr);
            Console.SetIn(oldIn);
        }
    }

    /// <summary>Runs Main; returns a sentence if it threw.</summary>
    static string? RunProgram(Assembly assembly)
    {
        var main = assembly.EntryPoint;
        if (main is null) return "There is no program to run: add some statements, or a Main method.";
        try
        {
            var args = main.GetParameters().Length == 1 ? new object?[] { Array.Empty<string>() } : null;
            var returned = main.Invoke(null, args);
            if (returned is Task task) task.GetAwaiter().GetResult();
            return null;
        }
        catch (Exception e)
        {
            return Describe(e);
        }
    }

    static List<CheckResult> RunChecks(Assembly assembly)
    {
        var checks = assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Select(m => (Method: m, Check: m.GetCustomAttribute<CheckAttribute>()))
            .Where(x => x.Check is not null)
            .OrderBy(x => x.Method.DeclaringType!.FullName).ThenBy(x => x.Method.MetadataToken)
            .ToList();

        var results = new List<CheckResult>();
        foreach (var (method, check) in checks)
        {
            try
            {
                var target = method.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);
                var returned = method.Invoke(target, null);
                if (returned is Task task) task.GetAwaiter().GetResult();
                results.Add(new CheckResult(check!.Description, true, null));
            }
            catch (Exception e)
            {
                results.Add(new CheckResult(check!.Description, false, Describe(e)));
            }
        }
        return results;
    }

    static string Describe(Exception e)
    {
        while (e is TargetInvocationException { InnerException: { } inner }) e = inner;
        if (e is AggregateException { InnerExceptions.Count: 1 } agg) e = agg.InnerExceptions[0];
        return e switch
        {
            CheckFailedException => e.Message,
            InsufficientExecutionStackException => "Your code called itself too many times (recursion that never stops).",
            _ => $"{e.GetType().Name}: {e.Message}",
        };
    }

    /// <summary>Keeps the first part of what the program prints, so a print loop cannot fill memory.</summary>
    sealed class BoundedWriter(int limit) : TextWriter
    {
        readonly StringBuilder text = new();
        public bool Truncated { get; private set; }
        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            lock (text)
            {
                if (text.Length < limit) text.Append(value);
                else Truncated = true;
            }
        }

        public override void Write(string? value)
        {
            if (value is null) return;
            lock (text)
            {
                var room = limit - text.Length;
                if (value.Length <= room) text.Append(value);
                else { text.Append(value, 0, Math.Max(0, room)); Truncated = true; }
            }
        }

        public override string ToString() { lock (text) return text.ToString(); }
    }
}
