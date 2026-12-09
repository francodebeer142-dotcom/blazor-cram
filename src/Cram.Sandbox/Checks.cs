namespace Cram.Sandbox;

/// <summary>Marks a hidden check in an exercise. The text is what the learner sees.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CheckAttribute(string description) : Attribute
{
    public string Description { get; } = description;
}

/// <summary>A check that failed, with a sentence for the learner.</summary>
public sealed class CheckFailedException(string message) : Exception(message);

/// <summary>Assertions for hidden checks, with messages a learner can act on.</summary>
public static class Expect
{
    public static void True(bool condition, string message)
    {
        if (!condition) throw new CheckFailedException(message);
    }

    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new CheckFailedException($"{what}: expected {Show(expected)}, got {Show(actual)}.");
    }

    /// <summary>Compares text with spaces and line endings evened out.</summary>
    public static void Text(string expected, string? actual, string what)
    {
        var e = Normalise(expected);
        var a = Normalise(actual ?? "");
        if (e != a) throw new CheckFailedException($"{what}: expected {Show(e)}, got {Show(a)}.");
    }

    public static void Lines(IReadOnlyList<string> expected, string actualOutput, string what = "Output")
    {
        var actual = actualOutput.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Select(l => l.TrimEnd()).ToList();
        for (var i = 0; i < Math.Max(expected.Count, actual.Count); i++)
        {
            var e = i < expected.Count ? expected[i] : null;
            var a = i < actual.Count ? actual[i] : null;
            if (e != a)
                throw new CheckFailedException(
                    $"{what}, line {i + 1}: expected {(e is null ? "no more lines" : Show(e))}, got {(a is null ? "no more lines" : Show(a))}.");
        }
    }

    static string Normalise(string s) => string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    static string Show<T>(T value) => value switch
    {
        null => "nothing",
        string s => $"\"{s}\"",
        _ => value.ToString() ?? "",
    };
}

/// <summary>What the learner's program printed, for checks on a program exercise.</summary>
public static class ProgramRun
{
    public static string Output { get; set; } = "";
}
