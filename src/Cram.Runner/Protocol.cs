using System.Text.Json;
using System.Text.Json.Serialization;
using Cram.Engine;

namespace Cram.Runner;

public enum RunKind { Warm, Program, Checks }

/// <summary>
/// One piece of work for the runner process. For checks, Kind says whether the learner's
/// files are components or a program; a program is run first and its output is given to the checks.
/// </summary>
public sealed record RunRequest(
    RunKind Run,
    IReadOnlyList<SourceFile> Files,
    CodeKind Kind = CodeKind.Program,
    IReadOnlyList<SourceFile>? HiddenFiles = null,
    string Stdin = "",
    int TimeoutMs = 5000);

public enum Outcome { Completed, DidNotCompile, Exception, TimedOut, Crashed }

public sealed record CheckResult(string Description, bool Passed, string? Message);

/// <summary>What came back from one run.</summary>
public sealed record RunResult(
    Outcome Outcome,
    IReadOnlyList<CompileError> Errors,
    string Output,
    bool OutputTruncated,
    IReadOnlyList<CheckResult> Checks,
    string? Message,
    double CompileMs,
    double RunMs)
{
    public bool AllChecksPassed => Outcome == Outcome.Completed && Checks.Count > 0 && Checks.All(c => c.Passed);

    public static RunResult Failed(Outcome outcome, string message, IReadOnlyList<CompileError>? errors = null, double compileMs = 0) =>
        new(outcome, errors ?? [], "", false, [], message, compileMs, 0);
}

/// <summary>A line on the runner's output: first "compiled", then "result".</summary>
sealed record RunnerMessage(string Type, RunResult? Result = null, bool CompiledOk = false);

static class Wire
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
