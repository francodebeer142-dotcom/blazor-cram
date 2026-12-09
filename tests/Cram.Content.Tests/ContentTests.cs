using Cram.Content;

namespace Cram.Content.Tests;

public class ContentTests
{
    static readonly ContentLibrary Library = new();

    [Fact]
    public void Everything_from_the_web_page_is_here()
    {
        Assert.Equal(16, Library.Lessons.Count);
        Assert.Equal(94, Library.Cards.Count);
        Assert.Equal(24, Library.Quiz.Count);
        Assert.Equal(7, Library.CheatSheet.Count);
    }

    [Fact]
    public void Ids_are_unique()
    {
        Assert.Equal(Library.Lessons.Count, Library.Lessons.Select(l => l.Id).Distinct().Count());
        Assert.Equal(Library.Cards.Count, Library.Cards.Select(c => c.Id).Distinct().Count());
        Assert.Equal(Library.Quiz.Count, Library.Quiz.Select(q => q.Id).Distinct().Count());
    }

    [Fact]
    public void Every_card_and_question_belongs_to_a_lesson()
    {
        var lessons = Library.Lessons.Select(l => l.Id).ToHashSet();
        Assert.All(Library.Cards, c => Assert.Contains(c.Topic, lessons));
        Assert.All(Library.Quiz, q => Assert.Contains(q.Topic, lessons));
    }

    [Fact]
    public void Every_lesson_has_cards()
    {
        Assert.All(Library.Lessons, l => Assert.Contains(Library.Cards, c => c.Topic == l.Id));
    }

    [Fact]
    public void Every_question_has_a_valid_answer()
    {
        Assert.All(Library.Quiz, q =>
        {
            Assert.True(q.Options.Count >= 2, q.Id);
            Assert.InRange(q.Answer, 0, q.Options.Count - 1);
            Assert.False(string.IsNullOrWhiteSpace(q.Why), q.Id);
        });
    }

    [Fact]
    public void Nothing_is_blank()
    {
        Assert.All(Library.Lessons, l => Assert.False(new[] { l.Title, l.Body, l.Code, l.Gotcha }.Any(string.IsNullOrWhiteSpace), l.Id));
        Assert.All(Library.Cards, c => Assert.False(string.IsNullOrWhiteSpace(c.Front) || string.IsNullOrWhiteSpace(c.Back), c.Id));
    }
}

public class SchedulerTests
{
    static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Good_moves_a_card_up_and_spaces_it_out()
    {
        var s = Scheduler.New("x");
        s = Scheduler.Apply(s, Grade.Good, Now);
        Assert.Equal(2, s.Box);
        Assert.Equal(Now.AddDays(1), s.DueUtc);
        for (var i = 0; i < 10; i++) s = Scheduler.Apply(s, Grade.Good, Now);
        Assert.Equal(5, s.Box);
        Assert.Equal(Now.AddDays(8), s.DueUtc);
    }

    [Fact]
    public void Again_sends_a_card_back_to_box_one_due_now()
    {
        var s = new CardState("x", 4, Now.AddDays(4));
        s = Scheduler.Apply(s, Grade.Again, Now);
        Assert.Equal(1, s.Box);
        Assert.True(Scheduler.IsDue(s, Now));
    }

    [Fact]
    public void Hard_keeps_the_box()
    {
        var s = Scheduler.Apply(new CardState("x", 3, Now), Grade.Hard, Now);
        Assert.Equal(3, s.Box);
        Assert.Equal(Now.AddDays(2), s.DueUtc);
    }

    [Fact]
    public void A_new_card_is_due()
    {
        Assert.True(Scheduler.IsDue(Scheduler.New("x"), Now));
    }
}

public class ProgressStoreTests : IDisposable
{
    readonly string path = Path.Combine(Path.GetTempPath(), $"cram-{Guid.NewGuid():N}.db");
    static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Progress_survives_reopening_the_file()
    {
        var store = new ProgressStore(path);
        store.MarkLessonRead("bind", Now);
        store.MarkLessonRead("bind", Now); // twice is harmless
        store.SaveCard(new CardState("bind-1", 3, Now.AddDays(2)), Now);
        store.SaveCard(new CardState("bind-1", 4, Now.AddDays(4)), Now); // update, not duplicate
        store.SaveQuiz(new QuizResult(Now, 7, 10, false));
        store.SaveQuiz(new QuizResult(Now, 9, 10, true));
        store.SetSetting("lesson", "life");

        var again = new ProgressStore(path);
        Assert.Equal(["bind"], again.ReadLessons());
        var card = Assert.Single(again.CardStates()).Value;
        Assert.Equal(4, card.Box);
        Assert.Equal(Now.AddDays(4), card.DueUtc);
        Assert.Equal(DateTimeKind.Utc, card.DueUtc.Kind);
        Assert.Equal(90, again.BestQuizPercent());
        Assert.Equal("life", again.Setting("lesson"));
        Assert.Null(again.Setting("missing"));
    }

    [Fact]
    public void A_new_file_starts_empty()
    {
        var store = new ProgressStore(path);
        Assert.Empty(store.ReadLessons());
        Assert.Empty(store.CardStates());
        Assert.Equal(0, store.BestQuizPercent());
    }

    public void Dispose() => File.Delete(path);
}

public class CodeHighlighterTests
{
    [Fact]
    public void Escapes_markup_and_colours_tokens()
    {
        var html = CodeHighlighter.ToHtml("<Counter @bind-Value=\"x\" /> // hi <b>");
        Assert.Contains("<span class=\"t\">&lt;Counter</span>", html);
        Assert.Contains("<span class=\"s\">&quot;x&quot;</span>", html);
        Assert.Contains("<span class=\"c\">// hi &lt;b&gt;</span>", html);
        Assert.DoesNotContain("<b>", html);
    }
}

public class StudyStateTests : IDisposable
{
    readonly string path = Path.Combine(Path.GetTempPath(), $"cram-{Guid.NewGuid():N}.db");

    sealed class FixedClock(DateTime now) : TimeProvider
    {
        public DateTime Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
    }

    [Fact]
    public void Grading_a_card_takes_it_out_of_due_and_is_kept_after_restart()
    {
        var clock = new FixedClock(new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc));
        var library = new ContentLibrary();
        var state = new StudyState(library, new ProgressStore(path), clock);
        var card = library.Cards[0];
        Assert.Equal(library.Cards.Count, state.DueCount);

        var changes = 0;
        state.Changed += () => changes++;
        state.Grade(card, Grade.Good);
        state.MarkRead("comp");
        state.SaveQuiz(8, 10, timed: true);

        Assert.Equal(3, changes);
        Assert.Equal(library.Cards.Count - 1, state.DueCount);

        var reopened = new StudyState(library, new ProgressStore(path), clock);
        Assert.Equal(2, reopened.State(card).Box);
        Assert.True(reopened.IsRead("comp"));
        Assert.Equal(80, reopened.BestQuizPercent);

        clock.Now = clock.Now.AddDays(1);
        Assert.Equal(library.Cards.Count, reopened.DueCount);
    }

    [Fact]
    public void Topic_percent_runs_from_zero_to_one_hundred()
    {
        var library = new ContentLibrary();
        var state = new StudyState(library, new ProgressStore(path), TimeProvider.System);
        Assert.Equal(0, state.TopicPercent("bind"));
        foreach (var c in library.Cards.Where(c => c.Topic == "bind"))
            for (var i = 0; i < 4; i++) state.Grade(c, Grade.Good);
        Assert.Equal(100, state.TopicPercent("bind"));
    }

    [Fact]
    public void Decks_hold_the_right_cards()
    {
        var library = new ContentLibrary();
        var state = new StudyState(library, new ProgressStore(path), TimeProvider.System);
        Assert.All(state.Deck("life", new Random(1)), c => Assert.Equal("life", c.Topic));
        Assert.Equal(library.Cards.Count, state.Deck("all", new Random(1)).Count);
        Assert.Equal(library.Cards.Count, state.Deck("weak", new Random(1)).Count);
    }

    [Fact]
    public void Current_lesson_is_remembered_and_defaults_to_the_first()
    {
        var library = new ContentLibrary();
        var state = new StudyState(library, new ProgressStore(path), TimeProvider.System);
        Assert.Equal(library.Lessons[0].Id, state.CurrentLesson);
        state.CurrentLesson = "forms";
        Assert.Equal("forms", new StudyState(library, new ProgressStore(path), TimeProvider.System).CurrentLesson);
    }

    public void Dispose() => File.Delete(path);
}

public class ExerciseProgressTests : IDisposable
{
    readonly string path = Path.Combine(Path.GetTempPath(), $"cram-{Guid.NewGuid():N}.db");

    [Fact]
    public void Attempts_passes_and_drafts_are_kept()
    {
        var library = new ContentLibrary();
        var exercise = library.Exercises[0];
        var file = exercise.Files[0];
        var state = new StudyState(library, new ProgressStore(path), TimeProvider.System);

        Assert.Equal(file.Starter, state.Code(exercise)[file.Name]);
        state.SaveDraft(exercise, file.Name, "my attempt");
        state.RecordAttempt(exercise.Id, passed: false);
        state.RecordAttempt(exercise.Id, passed: true);
        state.RecordAttempt(exercise.Id, passed: false); // a later failure does not undo the pass

        var reopened = new StudyState(library, new ProgressStore(path), TimeProvider.System);
        Assert.True(reopened.IsPassed(exercise.Id));
        Assert.Equal(1, reopened.ExercisesPassed);
        Assert.Equal("my attempt", reopened.Code(exercise)[file.Name]);
        Assert.Equal(3, new ProgressStore(path).ExerciseStates()[exercise.Id].Attempts);

        reopened.ResetDrafts(exercise);
        Assert.Equal(file.Starter, reopened.Code(exercise)[file.Name]);
    }

    public void Dispose() => File.Delete(path);
}
