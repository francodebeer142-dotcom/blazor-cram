using System.Text.Json;

namespace Cram.Content;

/// <summary>All study content, read from the JSON files built into this library.</summary>
public sealed class ContentLibrary
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<Lesson> Lessons { get; }
    public IReadOnlyList<Card> Cards { get; }
    public IReadOnlyList<QuizQuestion> Quiz { get; }
    public IReadOnlyList<CheatSection> CheatSheet { get; }
    public IReadOnlyList<Exercise> Exercises { get; }

    public ContentLibrary()
    {
        Lessons = Read<List<Lesson>>("lessons.json");
        Cards = Read<List<Card>>("cards.json");
        Quiz = Read<List<QuizQuestion>>("quiz.json");
        CheatSheet = Read<List<CheatSection>>("cheatsheet.json");
        Exercises = ReadExercises();
    }

    public Exercise? Exercise(string id) => Exercises.FirstOrDefault(e => e.Id == id);

    sealed record ExerciseMeta(string Title, string Topic, string Kind, string Prompt, string? Preview, string? Stdin);

    /// <summary>Each exercise is a folder: exercise.json, starter/, solution/ and Checks.cs.</summary>
    static List<Exercise> ReadExercises()
    {
        var assembly = typeof(ContentLibrary).Assembly;
        var files = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith("Exercises/", StringComparison.Ordinal))
            .ToDictionary(n => n.Replace('\\', '/'), n => n);

        string Text(string name)
        {
            using var stream = assembly.GetManifestResourceStream(files[name])!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Replace("\r\n", "\n");
        }

        return files.Keys
            .Where(n => n.EndsWith("/exercise.json", StringComparison.Ordinal))
            .Select(meta =>
            {
                var folder = meta[..meta.LastIndexOf('/')];
                var id = folder["Exercises/".Length..];
                var m = JsonSerializer.Deserialize<ExerciseMeta>(Text(meta), Json)!;
                var starters = files.Keys.Where(n => n.StartsWith($"{folder}/starter/", StringComparison.Ordinal)).Order();
                var exerciseFiles = starters.Select(s =>
                {
                    var name = s[(s.LastIndexOf('/') + 1)..];
                    var solution = $"{folder}/solution/{name}";
                    if (!files.ContainsKey(solution)) throw new InvalidOperationException($"Exercise {id}: {name} has no solution.");
                    return new ExerciseFile(name, Text(s), Text(solution));
                }).ToList();
                return new Exercise(id, m.Title, m.Topic, m.Kind, m.Prompt, m.Preview, exerciseFiles, Text($"{folder}/Checks.cs"), m.Stdin ?? "");
            })
            .OrderBy(e => e.Id)
            .ToList();
    }

    public Lesson? Lesson(string id) => Lessons.FirstOrDefault(l => l.Id == id);

    public string TopicTitle(string topicId) => Lesson(topicId)?.Title ?? topicId;

    static T Read<T>(string file)
    {
        using var stream = typeof(ContentLibrary).Assembly.GetManifestResourceStream($"Content.{file}")
            ?? throw new InvalidOperationException($"Content file {file} is missing from the build.");
        return JsonSerializer.Deserialize<T>(stream, Json)
            ?? throw new InvalidOperationException($"Content file {file} is empty.");
    }
}
