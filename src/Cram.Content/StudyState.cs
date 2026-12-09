namespace Cram.Content;

/// <summary>
/// The learner's progress as the screens see it: what is read, where each card stands,
/// the best quiz. Every change is saved at once and raises <see cref="Changed"/>.
/// </summary>
public sealed class StudyState
{
    const string LessonKey = "current_lesson";

    readonly ProgressStore store;
    readonly TimeProvider clock;
    readonly Dictionary<string, CardState> cards;
    readonly HashSet<string> read;

    public ContentLibrary Content { get; }
    public int BestQuizPercent { get; private set; }
    public event Action? Changed;

    public StudyState(ContentLibrary content, ProgressStore store, TimeProvider clock)
    {
        Content = content;
        this.store = store;
        this.clock = clock;
        cards = store.CardStates().ToDictionary(kv => kv.Key, kv => kv.Value);
        read = store.ReadLessons().ToHashSet();
        BestQuizPercent = store.BestQuizPercent();
    }

    DateTime Now => clock.GetUtcNow().UtcDateTime;

    // Lessons

    public bool IsRead(string lessonId) => read.Contains(lessonId);
    public int LessonsRead => Content.Lessons.Count(l => read.Contains(l.Id));

    public void MarkRead(string lessonId)
    {
        if (!read.Add(lessonId)) return;
        store.MarkLessonRead(lessonId, Now);
        Changed?.Invoke();
    }

    /// <summary>The lesson last opened, so the app reopens where the learner left off.</summary>
    public string CurrentLesson
    {
        get => store.Setting(LessonKey) is { } id && Content.Lesson(id) is not null ? id : Content.Lessons[0].Id;
        set => store.SetSetting(LessonKey, value);
    }

    // Cards

    public CardState State(Card card) => cards.TryGetValue(card.Id, out var s) ? s : Scheduler.New(card.Id);
    public bool IsDue(Card card) => Scheduler.IsDue(State(card), Now);
    public int DueCount => Content.Cards.Count(IsDue);
    public int Mastered => Content.Cards.Count(c => State(c).Box >= 4);
    public int InBox(int box) => Content.Cards.Count(c => State(c).Box == box);

    /// <summary>How far a topic's cards have climbed, 0–100 (all in box 1 = 0, all in box 5 = 100).</summary>
    public int TopicPercent(string topic)
    {
        var topicCards = Content.Cards.Where(c => c.Topic == topic).ToList();
        if (topicCards.Count == 0) return 0;
        var climbed = topicCards.Sum(c => State(c).Box - 1);
        return (int)Math.Round(climbed * 100.0 / (topicCards.Count * (Scheduler.Boxes - 1)));
    }

    public void Grade(Card card, Grade grade)
    {
        var next = Scheduler.Apply(State(card), grade, Now);
        cards[card.Id] = next;
        store.SaveCard(next, Now);
        Changed?.Invoke();
    }

    /// <summary>The cards for a deck: due, all, weak, or a lesson id.</summary>
    public List<Card> Deck(string deck, Random random)
    {
        var list = deck switch
        {
            "due" => Content.Cards.Where(IsDue).ToList(),
            "all" => Content.Cards.ToList(),
            "weak" => Content.Cards.Where(c => State(c).Box <= 2).ToList(),
            _ => Content.Cards.Where(c => c.Topic == deck).ToList(),
        };
        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list));
        if (deck == "due") list = list.OrderBy(c => State(c).Box).ToList();
        return list;
    }

    // Quiz

    public void SaveQuiz(int correct, int total, bool timed)
    {
        store.SaveQuiz(new QuizResult(Now, correct, total, timed));
        BestQuizPercent = store.BestQuizPercent();
        Changed?.Invoke();
    }
}
