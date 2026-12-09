namespace Cram.Content;

/// <summary>A lesson. Body, points and gotcha hold trusted HTML written for this app.</summary>
public sealed record Lesson(string Id, string Title, string Body, string Code, IReadOnlyList<string> Points, string Gotcha);

/// <summary>A flashcard. Front and back hold trusted HTML. Id never changes once published.</summary>
public sealed record Card(string Id, string Topic, string Front, string Back);

/// <summary>A multiple-choice question; Answer is the index of the right option.</summary>
public sealed record QuizQuestion(string Id, string Topic, string Question, IReadOnlyList<string> Options, int Answer, string Why);

public sealed record CheatRow(string Write, string Meaning);

public sealed record CheatSection(string Section, IReadOnlyList<CheatRow> Rows);

/// <summary>A file the learner edits: what they start from and the model answer.</summary>
public sealed record ExerciseFile(string Name, string Starter, string Solution);

/// <summary>
/// A coding exercise with hidden checks. Kind is "components" or "program". Preview names the
/// component to show running beside the editor. Prompt is trusted HTML written for this app.
/// </summary>
public sealed record Exercise(
    string Id, string Title, string Topic, string Kind, string Prompt, string? Preview,
    IReadOnlyList<ExerciseFile> Files, string Checks, string Stdin);
