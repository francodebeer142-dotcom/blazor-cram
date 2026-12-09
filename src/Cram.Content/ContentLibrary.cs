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

    public ContentLibrary()
    {
        Lessons = Read<List<Lesson>>("lessons.json");
        Cards = Read<List<Card>>("cards.json");
        Quiz = Read<List<QuizQuestion>>("quiz.json");
        CheatSheet = Read<List<CheatSection>>("cheatsheet.json");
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
