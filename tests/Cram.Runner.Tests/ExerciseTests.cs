using Cram.Content;
using Cram.Engine;
using Cram.Runner;

namespace Cram.Runner.Tests;

/// <summary>
/// Every exercise is proven: its model answer passes every hidden check, and its starting
/// point, its bug version and its emptied gaps do not. A check that cannot fail, or an answer
/// that is wrong, fails the build. Every Predict item compiles and runs.
/// </summary>
public class ExerciseTests(RunnerFixture runner) : IClassFixture<RunnerFixture>
{
    static readonly ContentLibrary Library = new();

    public static TheoryData<string> Ids() => new(Library.Exercises.Where(e => e.Predict is null).Select(e => e.Id));
    public static TheoryData<string> BugIds() => new(Library.Exercises.Where(e => e.Files.Any(f => f.Buggy is not null)).Select(e => e.Id));
    public static TheoryData<string> GapIds() => new(Library.Exercises.Where(e => e.Files.Any(f => f.Gapped is not null)).Select(e => e.Id));
    public static TheoryData<string> PredictIds() => new(Library.Exercises.Where(e => e.Predict is not null).Select(e => e.Id));

    static string Explain(RunResult result) =>
        $"{result.Outcome} {result.Message}\n" +
        string.Join("\n", result.Errors.Select(x => x.ToString())) +
        string.Join("\n", result.Checks.Select(c => $"{(c.Passed ? "pass" : "FAIL")} {c.Description}: {c.Message}"));

    static RunRequest Request(Exercise e, Func<ExerciseFile, string> text) => new(
        RunKind.Checks,
        e.Files.Select(f => new SourceFile(f.Name, text(f))).ToList(),
        e.Kind == "program" ? CodeKind.Program : CodeKind.Components,
        [new SourceFile("Checks.cs", e.Checks)],
        e.Stdin,
        TimeoutMs: 20000);

    [Fact]
    public void Exercises_are_well_formed()
    {
        Assert.NotEmpty(Library.Exercises);
        Assert.All(Library.Exercises, e =>
        {
            Assert.Contains(e.Kind, new[] { "components", "program" });
            if (e.Preview is not null) Assert.Contains(e.Files, f => f.Name == e.Preview + ".razor");
        });
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public async Task The_model_answer_passes_every_check(string id)
    {
        var e = Library.Exercise(id)!;
        var result = await runner.Client.RunAsync(Request(e, f => f.Solution));
        Assert.True(result.AllChecksPassed, Explain(result));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public async Task The_starting_point_does_not_pass(string id)
    {
        var e = Library.Exercise(id)!;
        var result = await runner.Client.RunAsync(Request(e, f => f.Starter));
        Assert.False(result.AllChecksPassed, "the starting code already passes, so the checks prove nothing");
        // It should still compile, so the learner starts from running code with failing checks.
        Assert.NotEqual(Outcome.DidNotCompile, result.Outcome);
    }

    [Theory]
    [MemberData(nameof(BugIds))]
    public async Task The_bug_version_compiles_and_fails_a_check(string id)
    {
        var e = Library.Exercise(id)!;
        var result = await runner.Client.RunAsync(Request(e, f => f.Buggy ?? f.Solution));
        Assert.Equal(Outcome.Completed, result.Outcome);
        Assert.False(result.AllChecksPassed, "the bug version passes every check, so there is nothing to fix");
        if (result.Checks.Count > 1) Assert.Contains(result.Checks, c => c.Passed); // one fault, not a broken page
    }

    [Theory]
    [MemberData(nameof(GapIds))]
    public async Task Emptied_gaps_do_not_pass(string id)
    {
        var e = Library.Exercise(id)!;
        string Emptied(ExerciseFile f) => f.Gapped is null ? f.Solution : string.Concat(Gaps.Split(f.Gapped).Select(p => p.IsGap ? "" : p.Text));
        var result = await runner.Client.RunAsync(Request(e, Emptied));
        Assert.False(result.AllChecksPassed, "leaving the gaps empty still passes, so the gaps ask for nothing");
    }

    [Theory]
    [MemberData(nameof(PredictIds))]
    public async Task A_predict_item_compiles_and_shows_something(string id)
    {
        var e = Library.Exercise(id)!;
        var files = e.Files.Select(f => new SourceFile(f.Name, f.Solution)).ToList();
        if (e.IsProgram)
        {
            var result = await runner.Client.RunAsync(new RunRequest(RunKind.Program, files, Stdin: e.Stdin));
            Assert.Equal(Outcome.Completed, result.Outcome);
            Assert.False(string.IsNullOrWhiteSpace(result.Output));
        }
        else
        {
            var render = $$"""
                using Bunit;
                using Cram.Sandbox;
                public class RenderCheck
                {
                    [Check("renders text")]
                    public void Renders()
                    {
                        using var ctx = new BunitContext();
                        var cut = ctx.Render<UserCode.{{e.Preview}}>();
                        Expect.True(cut.Find("*").TextContent.Trim().Length > 0, "nothing shown");
                    }
                }
                """;
            var result = await runner.Client.RunAsync(new RunRequest(RunKind.Checks, files, CodeKind.Components, [new SourceFile("Checks.cs", render)], TimeoutMs: 20000));
            Assert.True(result.AllChecksPassed, Explain(result));
        }
    }
}
