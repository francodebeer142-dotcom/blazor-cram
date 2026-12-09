namespace Cram.Content;

/// <summary>
/// One thing the review schedule tracks: a flashcard, or one mode of an exercise.
/// Items of the same exercise are siblings: like Anki, answering one hides the others until tomorrow.
/// </summary>
public sealed record ReviewItem(string Id, string NoteId, string Topic, Card? Card, Exercise? Exercise, Mode Mode)
{
    public bool IsCard => Card is not null;

    public static string CardId(Card card) => $"card:{card.Id}";
    public static string CodeId(Exercise exercise, Mode mode) => $"code:{exercise.Id}:{ModeNames.Slug(mode)}";
}

/// <summary>How much is waiting today, counted the way Anki counts: new, learning, review.</summary>
public sealed record DueCounts(int New, int Learning, int Review)
{
    public int Total => New + Learning + Review;
}

/// <summary>
/// The learner's progress as the screens see it: what is read, the review schedule, exercises,
/// the best quiz. Every change is saved at once and raises <see cref="Changed"/>.
/// </summary>
public sealed class StudyState
{
    const string LessonKey = "current_lesson";
    const string NewPerDayKey = "new_per_day";
    const string ReviewsPerDayKey = "reviews_per_day";

    /// <summary>Anki's defaults.</summary>
    public const int DefaultNewPerDay = 20, DefaultReviewsPerDay = 200;

    /// <summary>Anki shows learning steps up to 20 minutes early when nothing else is left.</summary>
    static readonly TimeSpan LearnAhead = TimeSpan.FromMinutes(20);

    readonly ProgressStore store;
    readonly TimeProvider clock;
    readonly Dictionary<string, ReviewState> states;
    readonly HashSet<string> read;
    readonly Dictionary<string, ExerciseProgress> exercises;
    readonly Dictionary<string, ReviewItem> itemsById;

    public ContentLibrary Content { get; }
    public int BestQuizPercent { get; private set; }

    /// <summary>Every review item, in the order new ones are introduced: lesson by lesson, cards before code.</summary>
    public IReadOnlyList<ReviewItem> Items { get; }

    public event Action? Changed;

    public StudyState(ContentLibrary content, ProgressStore store, TimeProvider clock)
    {
        Content = content;
        this.store = store;
        this.clock = clock;
        states = store.ReviewStates().ToDictionary(kv => kv.Key, kv => kv.Value);
        read = store.ReadLessons().ToHashSet();
        exercises = store.ExerciseStates().ToDictionary(kv => kv.Key, kv => kv.Value);
        BestQuizPercent = store.BestQuizPercent();
        Items = BuildItems(content);
        itemsById = Items.ToDictionary(i => i.Id);
    }

    static List<ReviewItem> BuildItems(ContentLibrary content)
    {
        var order = content.Lessons.Select((l, i) => (l.Id, i)).ToDictionary(x => x.Id, x => x.i);
        int Rank(string topic) => order.TryGetValue(topic, out var i) ? i : int.MaxValue;
        var cards = content.Cards.Select(c => new ReviewItem(ReviewItem.CardId(c), ReviewItem.CardId(c), c.Topic, c, null, default));
        var code = content.Exercises.SelectMany(e => e.ReviewModes.Select(m =>
            new ReviewItem(ReviewItem.CodeId(e, m), $"code:{e.Id}", e.Topic, null, e, m)));
        return cards.Select((item, i) => (item, kind: 0, i))
            .Concat(code.Select((item, i) => (item, kind: 1, i)))
            .OrderBy(x => Rank(x.item.Topic)).ThenBy(x => x.kind).ThenBy(x => x.i)
            .Select(x => x.item)
            .ToList();
    }

    DateTime Now => clock.GetUtcNow().UtcDateTime;
    TimeZoneInfo Zone => clock.LocalTimeZone;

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

    // Review schedule

    public int NewPerDay
    {
        get => int.TryParse(store.Setting(NewPerDayKey), out var n) ? n : DefaultNewPerDay;
        set { store.SetSetting(NewPerDayKey, Math.Clamp(value, 0, 9999).ToString()); Changed?.Invoke(); }
    }

    public int ReviewsPerDay
    {
        get => int.TryParse(store.Setting(ReviewsPerDayKey), out var n) ? n : DefaultReviewsPerDay;
        set { store.SetSetting(ReviewsPerDayKey, Math.Clamp(value, 0, 99999).ToString()); Changed?.Invoke(); }
    }

    public ReviewItem Item(Card card) => itemsById[ReviewItem.CardId(card)];
    public ReviewItem? Item(Exercise exercise, Mode mode) => itemsById.GetValueOrDefault(ReviewItem.CodeId(exercise, mode));

    public ReviewState State(ReviewItem item) => states.TryGetValue(item.Id, out var s) ? s : Scheduler.New(item.Id);
    public ReviewState State(Card card) => State(Item(card));

    /// <summary>The wait each button would give, for the label under it.</summary>
    public string Preview(ReviewItem item, Grade grade) => Scheduler.Preview(State(item), grade, Now, Zone);

    public void Answer(ReviewItem item, Grade grade)
    {
        var before = State(item);
        var next = Scheduler.Apply(before, grade, Now, Zone);
        states[item.Id] = next;
        store.SaveReview(next, grade, before.Phase, Now);
        Changed?.Invoke();
    }

    sealed record Today(List<ReviewItem> Learning, List<ReviewItem> Reviews, List<ReviewItem> New, List<ReviewItem> Ahead);

    /// <summary>What is waiting today among the items a filter lets through.</summary>
    Today Plan(Func<ReviewItem, bool>? filter)
    {
        var now = Now;
        var answered = store.AnswersSince(Scheduler.DayStartUtc(now, Zone));
        var newLeft = Math.Max(0, NewPerDay - answered.Count(a => a.PhaseBefore == Phase.New));
        var reviewsLeft = Math.Max(0, ReviewsPerDay - answered.Count(a => a.PhaseBefore == Phase.Review));
        var answeredIds = answered.Select(a => a.ItemId).ToHashSet();
        var notesAnswered = answeredIds.Where(itemsById.ContainsKey).Select(id => itemsById[id].NoteId).ToHashSet();

        // Like Anki, an item whose sibling was answered today waits until tomorrow (learning steps excepted).
        bool Buried(ReviewItem i) => notesAnswered.Contains(i.NoteId) && !answeredIds.Contains(i.Id);

        var learning = new List<ReviewItem>();
        var ahead = new List<ReviewItem>();
        var reviews = new List<ReviewItem>();
        var fresh = new List<ReviewItem>();
        var newNotes = new HashSet<string>();
        foreach (var item in Items)
        {
            if (filter is not null && !filter(item)) continue;
            var s = State(item);
            switch (s.Phase)
            {
                case Phase.Learning or Phase.Relearning when s.DueUtc <= now:
                    learning.Add(item); break;
                case Phase.Learning or Phase.Relearning when s.DueUtc <= now + LearnAhead:
                    ahead.Add(item); break;
                case Phase.Review when Scheduler.IsDue(s, now, Zone) && !Buried(item):
                    reviews.Add(item); break;
                case Phase.New when !Buried(item) && newNotes.Add(item.NoteId):
                    fresh.Add(item); break;
            }
        }
        return new Today(
            learning.OrderBy(i => State(i).DueUtc).ToList(),
            reviews.OrderBy(i => State(i).DueUtc).Take(reviewsLeft).ToList(),
            fresh.Take(newLeft).ToList(),
            ahead.OrderBy(i => State(i).DueUtc).ToList());
    }

    public DueCounts Counts(Func<ReviewItem, bool>? filter = null)
    {
        var t = Plan(filter);
        return new DueCounts(t.New.Count, t.Learning.Count, t.Reviews.Count);
    }

    /// <summary>
    /// The next item to study: a learning step that is due, then a review, then a new item;
    /// when none is left, a learning step due within 20 minutes. Null when today is done.
    /// </summary>
    public ReviewItem? NextDue(Func<ReviewItem, bool>? filter = null)
    {
        var t = Plan(filter);
        return t.Learning.FirstOrDefault() ?? t.Reviews.FirstOrDefault() ?? t.New.FirstOrDefault() ?? t.Ahead.FirstOrDefault();
    }

    /// <summary>When the next learning step comes due, if any item is still in learning.</summary>
    public DateTime? NextLearningDue(Func<ReviewItem, bool>? filter = null) =>
        Items.Where(i => filter is null || filter(i))
            .Select(State)
            .Where(s => s.Phase is Phase.Learning or Phase.Relearning)
            .Select(s => (DateTime?)s.DueUtc)
            .Min();

    public static bool IsCode(ReviewItem i) => !i.IsCard;
    public static bool IsCardItem(ReviewItem i) => i.IsCard;

    /// <summary>
    /// The next item for a sprint: code that is due first; when none is, the code item seen
    /// longest ago; then code not yet started. Never one already in this sprint.
    /// </summary>
    public ReviewItem? NextForSprint(IReadOnlySet<string> used)
    {
        bool Fits(ReviewItem i) => IsCode(i) && !used.Contains(i.Id);
        return NextDue(Fits)
            ?? Items.Where(Fits).Where(i => State(i).Phase != Phase.New).OrderBy(i => State(i).DueUtc).FirstOrDefault()
            ?? Items.FirstOrDefault(Fits);
    }

    // Progress readouts

    public int DueCount => Counts().Total;
    public int Mature => Items.Count(i => State(i).IsMature);

    public (int New, int Learning, int Young, int Mature) Breakdown(Func<ReviewItem, bool>? filter = null)
    {
        var list = Items.Where(i => filter is null || filter(i)).Select(State).ToList();
        return (list.Count(s => s.Phase == Phase.New),
                list.Count(s => s.Phase is Phase.Learning or Phase.Relearning),
                list.Count(s => s.Phase == Phase.Review && !s.IsMature),
                list.Count(s => s.IsMature));
    }

    /// <summary>How far a topic has come, 0–100: each item counts in full once mature (21 days).</summary>
    public int TopicPercent(string topic)
    {
        var list = Items.Where(i => i.Topic == topic).Select(State).ToList();
        if (list.Count == 0) return 0;
        var sum = list.Sum(s => s.Phase == Phase.Review ? Math.Min(21, s.IntervalDays) / 21.0 : 0);
        return (int)Math.Round(sum * 100 / list.Count);
    }

    /// <summary>The cards for a free-study deck: all, forgotten (pressed Again at least once), or a lesson id.</summary>
    public List<Card> Deck(string deck, Random random)
    {
        var list = deck switch
        {
            "all" => Content.Cards.ToList(),
            "weak" => Content.Cards.Where(c => State(c).Fails > 0).ToList(),
            _ => Content.Cards.Where(c => c.Topic == deck).ToList(),
        };
        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list));
        return list;
    }

    // Exercises

    public IEnumerable<Exercise> CodingExercises => Content.Exercises.Where(e => e.Predict is null);
    public bool IsPassed(string exerciseId) => exercises.TryGetValue(exerciseId, out var e) && e.Passed;
    public int ExercisesPassed => CodingExercises.Count(e => IsPassed(e.Id));

    public void RecordAttempt(string exerciseId, bool passed)
    {
        store.RecordAttempt(exerciseId, passed, Now);
        var before = exercises.TryGetValue(exerciseId, out var e) ? e : new ExerciseProgress(exerciseId, 0, false);
        exercises[exerciseId] = before with { Attempts = before.Attempts + 1, Passed = before.Passed || passed };
        Changed?.Invoke();
    }

    static string Workspace(Exercise exercise, Mode mode) =>
        mode == Mode.Build ? exercise.Id : $"{exercise.Id}:{ModeNames.Slug(mode)}";

    /// <summary>The learner's code for each file in a mode: their saved draft, or what the mode starts from.</summary>
    public Dictionary<string, string> Code(Exercise exercise, Mode mode = Mode.Build)
    {
        var drafts = store.Drafts(Workspace(exercise, mode));
        return exercise.Files.ToDictionary(f => f.Name, f => drafts.TryGetValue(f.Name, out var d) ? d : exercise.StartText(f, mode));
    }

    public void SaveDraft(Exercise exercise, string fileName, string text, Mode mode = Mode.Build)
    {
        var start = exercise.StartText(exercise.Files.First(f => f.Name == fileName), mode);
        if (text == start) return;
        store.SaveDraft(Workspace(exercise, mode), fileName, text, Now);
    }

    public void ResetDrafts(Exercise exercise, Mode mode = Mode.Build) => store.ClearDrafts(Workspace(exercise, mode));

    // Typing and sprints

    public void SaveTyping(ReviewItem item, int chars, int mistakes, long ms) => store.SaveTyping(item.Id, chars, mistakes, ms, Now);
    public double? BestTyping(ReviewItem item) => store.BestTyping(item.Id);

    public void SaveSprint(int minutes, int done, int passed)
    {
        store.SaveSprint(Now, minutes, done, passed);
        Changed?.Invoke();
    }

    public int BestSprint(int minutes) => store.BestSprint(minutes);

    // Quiz

    public void SaveQuiz(int correct, int total, bool timed)
    {
        store.SaveQuiz(new QuizResult(Now, correct, total, timed));
        BestQuizPercent = store.BestQuizPercent();
        Changed?.Invoke();
    }
}
