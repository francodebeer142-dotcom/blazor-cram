namespace Cram.Content;

/// <summary>
/// A lesson. Body, points and gotcha hold trusted HTML written for this app. Docs is the
/// Microsoft Learn page (for .NET 10) the lesson was checked against. Code is the sample, as
/// named files (see <see cref="Samples"/>); Support is hidden code it needs to compile, such as
/// the types it uses, and is never shown.
/// </summary>
public sealed record Lesson(string Id, string Title, string Body, string Code, IReadOnlyList<string> Points, string Gotcha, string Docs, string? Support = null);

/// <summary>A flashcard. Front and back hold trusted HTML. Id never changes once published.</summary>
public sealed record Card(string Id, string Topic, string Front, string Back);

/// <summary>A multiple-choice question; Answer is the index of the right option.</summary>
public sealed record QuizQuestion(string Id, string Topic, string Question, IReadOnlyList<string> Options, int Answer, string Why);

public sealed record CheatRow(string Write, string Meaning);

public sealed record CheatSection(string Section, IReadOnlyList<CheatRow> Rows);

/// <summary>
/// A file the learner edits. Solution is the model answer. Gapped is the model answer with the
/// parts to fill in marked ⟦like this⟧ (null when the file has no gaps); Buggy is a version with a
/// bug to fix (null when there is none).
/// </summary>
public sealed record ExerciseFile(string Name, string Starter, string Solution, string? Gapped = null, string? Buggy = null);

/// <summary>The ways of practising an exercise.</summary>
public enum Mode
{
    /// <summary>Finish the starting code until the checks pass.</summary>
    Build,
    /// <summary>Copy-type the model answer exactly, then see it run.</summary>
    Type,
    /// <summary>The model answer with its key parts left blank.</summary>
    Gap,
    /// <summary>Write it from the description alone, in an empty editor.</summary>
    Recall,
    /// <summary>Code that compiles but behaves wrong.</summary>
    Bug,
    /// <summary>Read the code, say what it prints or shows, then run it.</summary>
    Predict,
}

/// <summary>
/// A coding exercise. Kind is "components" or "program". Preview names the component to show
/// running. Prompt and BugHint are trusted HTML written for this app. An exercise with a Predict
/// question has no checks: the learner says what the code prints or shows.
/// </summary>
public sealed record Exercise(
    string Id, string Title, string Topic, string Kind, string Prompt, string? Preview,
    IReadOnlyList<ExerciseFile> Files, string Checks, string Stdin, string? BugHint = null, string? Predict = null)
{
    public bool IsProgram => Kind == "program";

    public IReadOnlyList<Mode> Modes
    {
        get
        {
            if (Predict is not null) return [Mode.Predict];
            var modes = new List<Mode> { Mode.Build, Mode.Type };
            if (Files.Any(f => f.Gapped is not null)) modes.Add(Mode.Gap);
            modes.Add(Mode.Recall);
            if (Files.Any(f => f.Buggy is not null)) modes.Add(Mode.Bug);
            return modes;
        }
    }

    /// <summary>The modes that join the review schedule: all but Build, which is open practice.</summary>
    public IEnumerable<Mode> ReviewModes => Modes.Where(m => m != Mode.Build);

    /// <summary>The files a mode starts from.</summary>
    public string StartText(ExerciseFile f, Mode mode) => mode switch
    {
        Mode.Build => f.Starter,
        Mode.Recall => f.Starter == f.Solution ? f.Solution : "",
        Mode.Bug => f.Buggy ?? f.Solution,
        _ => f.Solution,
    };
}

/// <summary>The words a learner sees for each mode.</summary>
public static class ModeNames
{
    public static string Title(Mode m) => m switch
    {
        Mode.Build => "Build it",
        Mode.Type => "Type it",
        Mode.Gap => "Fill the gap",
        Mode.Recall => "Recall",
        Mode.Bug => "Fix the bug",
        _ => "Predict",
    };

    public static string Slug(Mode m) => m.ToString().ToLowerInvariant();

    public static Mode? FromSlug(string? slug) =>
        Enum.TryParse<Mode>(slug, ignoreCase: true, out var m) ? m : null;
}

/// <summary>Text with gaps marked ⟦like this⟧, split into the parts shown and the parts to fill in.</summary>
public static class Gaps
{
    public const char Open = '⟦', Close = '⟧';

    public sealed record Part(string Text, bool IsGap);

    public static IReadOnlyList<Part> Split(string marked)
    {
        var parts = new List<Part>();
        var at = 0;
        while (at < marked.Length)
        {
            var open = marked.IndexOf(Open, at);
            if (open < 0) { parts.Add(new(marked[at..], false)); break; }
            var close = marked.IndexOf(Close, open + 1);
            if (close < 0) throw new FormatException("A gap opened with ⟦ is not closed with ⟧.");
            if (open > at) parts.Add(new(marked[at..open], false));
            parts.Add(new(marked[(open + 1)..close], true));
            at = close + 1;
        }
        return parts;
    }

    /// <summary>The text with the markers taken out: the model answer.</summary>
    public static string Strip(string marked) => marked.Replace(Open.ToString(), "").Replace(Close.ToString(), "");
}
