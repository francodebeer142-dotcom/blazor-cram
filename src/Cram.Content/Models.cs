namespace Cram.Content;

/// <summary>A lesson. Body, points and gotcha hold trusted HTML written for this app.</summary>
public sealed record Lesson(string Id, string Title, string Body, string Code, IReadOnlyList<string> Points, string Gotcha);

/// <summary>A flashcard. Front and back hold trusted HTML. Id never changes once published.</summary>
public sealed record Card(string Id, string Topic, string Front, string Back);

/// <summary>A multiple-choice question; Answer is the index of the right option.</summary>
public sealed record QuizQuestion(string Id, string Topic, string Question, IReadOnlyList<string> Options, int Answer, string Why);

public sealed record CheatRow(string Write, string Meaning);

public sealed record CheatSection(string Section, IReadOnlyList<CheatRow> Rows);
