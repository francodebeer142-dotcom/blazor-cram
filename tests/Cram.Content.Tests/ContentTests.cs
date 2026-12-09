using Cram.Content;

namespace Cram.Content.Tests;

public class ContentTests
{
    static readonly ContentLibrary Library = new();

    [Fact]
    public void The_planned_content_is_here()
    {
        Assert.Equal(31, Library.Lessons.Count);
        Assert.True(Library.Cards.Count >= 300, $"{Library.Cards.Count} cards");
        Assert.True(Library.Quiz.Count >= 150, $"{Library.Quiz.Count} questions");
        Assert.True(Library.CheatSheet.Sum(s => s.Rows.Count) >= 150, "the cheat sheet is short"); // completeness: Cram.Reference.Tests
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
    public void Every_lesson_links_to_the_net_10_docs()
    {
        Assert.All(Library.Lessons, l =>
        {
            Assert.StartsWith("https://learn.microsoft.com/aspnet/core/", l.Docs);
            Assert.EndsWith("?view=aspnetcore-10.0", l.Docs);
        });
    }

    [Fact]
    public void Every_lesson_has_cards_and_questions()
    {
        Assert.All(Library.Lessons, l =>
        {
            Assert.True(Library.Cards.Count(c => c.Topic == l.Id) >= 4, $"{l.Id} has few cards");
            Assert.Contains(Library.Quiz, q => q.Topic == l.Id);
        });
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
        Assert.All(Library.Lessons, l => Assert.NotEmpty(l.Points));
        Assert.All(Library.Cards, c => Assert.False(string.IsNullOrWhiteSpace(c.Front) || string.IsNullOrWhiteSpace(c.Back), c.Id));
    }

    [Fact]
    public void There_are_about_a_hundred_exercises()
    {
        Assert.True(Library.Exercises.Count >= 100, $"{Library.Exercises.Count} exercises");
        Assert.True(Library.Exercises.Count(e => e.Predict is null) >= 60, "fewer than 60 to write");
        Assert.True(Library.Exercises.Count(e => e.Files.Any(f => f.Gapped is not null)) >= 60, "fewer than 60 with gaps to fill");
        Assert.True(Library.Exercises.Count(e => e.Files.Any(f => f.Buggy is not null)) >= 60, "fewer than 60 with a bug to fix");
    }

    [Fact]
    public void Every_exercise_belongs_to_a_lesson_and_has_what_its_modes_need()
    {
        var lessons = Library.Lessons.Select(l => l.Id).ToHashSet();
        Assert.All(Library.Exercises, e =>
        {
            Assert.Contains(e.Topic, lessons);
            Assert.NotEmpty(e.Files);
            if (e.Predict is not null)
            {
                Assert.Equal([Mode.Predict], e.Modes);
                Assert.Equal("", e.Checks);
                Assert.True(e.IsProgram || e.Preview is not null, $"{e.Id}: a component to predict needs a preview");
            }
            else
            {
                Assert.Contains("[Check(", e.Checks);
                Assert.Equal(e.Files.Any(f => f.Buggy is not null), e.BugHint is not null);
            }
            Assert.All(e.Files, f => Assert.DoesNotContain(Gaps.Open, f.Solution));
        });
    }

    [Fact]
    public void The_samples_cover_every_mode()
    {
        var modes = Library.Exercises.SelectMany(e => e.Modes).ToHashSet();
        Assert.Equal(Enum.GetValues<Mode>().ToHashSet(), modes);
        Assert.Contains(Library.Exercises, e => e.Predict is not null && e.IsProgram);
        Assert.Contains(Library.Exercises, e => e.Predict is not null && !e.IsProgram);
    }

    [Fact]
    public void Gaps_split_into_shown_and_hidden_parts()
    {
        var parts = Gaps.Split("a ⟦b⟧ c⟦d⟧");
        Assert.Equal([new Gaps.Part("a ", false), new("b", true), new(" c", false), new("d", true)], parts);
        Assert.Equal("a b cd", Gaps.Strip("a ⟦b⟧ c⟦d⟧"));
        Assert.Throws<FormatException>(() => Gaps.Split("a ⟦b"));
    }
}

public class SchedulerTests
{
    static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
    static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    static ReviewState Answer(ReviewState s, params Grade[] grades)
    {
        foreach (var g in grades) s = Scheduler.Apply(s, g, Now, Utc);
        return s;
    }

    static ReviewState InReview(int days, double ease = 2.5) =>
        Scheduler.New("x") with { Phase = Phase.Review, IntervalDays = days, Ease = ease, DueUtc = Now };

    [Fact]
    public void A_new_item_steps_through_one_and_ten_minutes_then_graduates_to_one_day()
    {
        var s = Answer(Scheduler.New("x"), Grade.Good);
        Assert.Equal(Phase.Learning, s.Phase);
        Assert.Equal(Now.AddMinutes(10), s.DueUtc);

        s = Answer(s, Grade.Good);
        Assert.Equal(Phase.Review, s.Phase);
        Assert.Equal(1, s.IntervalDays);
        Assert.Equal(new DateTime(2026, 12, 10, 4, 0, 0, DateTimeKind.Utc), s.DueUtc); // the next study day starts at 4 am
        Assert.Equal(2, s.Reps);
    }

    [Fact]
    public void Learning_buttons_match_anki()
    {
        var s = Scheduler.New("x");
        Assert.Equal(Now.AddMinutes(1), Answer(s, Grade.Again).DueUtc);
        Assert.Equal(Now.AddMinutes(5.5), Answer(s, Grade.Hard).DueUtc);
        var easy = Answer(s, Grade.Easy);
        Assert.Equal((Phase.Review, 4), (easy.Phase, easy.IntervalDays));
        Assert.Equal(["1m", "6m", "10m", "4d"],
            new[] { Grade.Again, Grade.Hard, Grade.Good, Grade.Easy }.Select(g => Scheduler.Preview(s, g, Now, Utc)));
    }

    [Fact]
    public void Review_buttons_multiply_the_interval_and_move_the_ease()
    {
        var s = InReview(10);
        var hard = Answer(s, Grade.Hard);
        var good = Answer(s, Grade.Good);
        var easy = Answer(s, Grade.Easy);
        Assert.Equal((12, 2.35), (hard.IntervalDays, Math.Round(hard.Ease, 2)));
        Assert.Equal((25, 2.5), (good.IntervalDays, good.Ease));
        Assert.Equal((32, 2.65), (easy.IntervalDays, Math.Round(easy.Ease, 2)));
    }

    [Fact]
    public void A_late_review_gets_credit_for_the_extra_days()
    {
        var s = InReview(10) with { DueUtc = Now.AddDays(-4) };
        Assert.Equal(30, Answer(s, Grade.Good).IntervalDays); // (10 + 4/2) × 2.5
    }

    [Fact]
    public void Forgetting_a_review_relearns_it_then_starts_again_at_one_day()
    {
        var s = Answer(InReview(30), Grade.Again);
        Assert.Equal(Phase.Relearning, s.Phase);
        Assert.Equal((1, 1), (s.Lapses, s.Fails));
        Assert.Equal(2.3, Math.Round(s.Ease, 2));
        Assert.Equal(Now.AddMinutes(10), s.DueUtc);

        s = Answer(s, Grade.Good);
        Assert.Equal((Phase.Review, 1), (s.Phase, s.IntervalDays));
    }

    [Fact]
    public void Ease_never_drops_below_130_percent()
    {
        var s = InReview(10, ease: 1.35);
        Assert.Equal(1.3, Answer(s, Grade.Hard).Ease);
        Assert.Equal(1.3, Answer(s, Grade.Again).Ease);
    }

    [Fact]
    public void A_review_is_due_from_4_am_on_its_day_in_local_time()
    {
        var plus10 = TimeZoneInfo.CreateCustomTimeZone("plus10", TimeSpan.FromHours(10), "plus10", "plus10");
        // 4 am on 10 December at UTC+10 is 18:00 UTC on 9 December.
        var s = InReview(1) with { DueUtc = new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc) };
        Assert.False(Scheduler.IsDue(s, new DateTime(2026, 12, 9, 17, 30, 0, DateTimeKind.Utc), plus10));
        Assert.True(Scheduler.IsDue(s, new DateTime(2026, 12, 9, 18, 30, 0, DateTimeKind.Utc), plus10));

        var graduated = Scheduler.Apply(Scheduler.New("x") with { Phase = Phase.Learning, Step = 1 }, Grade.Good,
            new DateTime(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc), plus10); // 1 am local: still the 9th's study day
        Assert.Equal(new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc), graduated.DueUtc);
    }

    [Fact]
    public void A_new_item_is_not_due_until_it_is_introduced()
    {
        Assert.False(Scheduler.IsDue(Scheduler.New("x"), Now, Utc));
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
        var first = Scheduler.New("card:bind-1") with { Phase = Phase.Learning, DueUtc = Now.AddMinutes(10) };
        store.SaveReview(first, Grade.Good, Phase.New, Now);
        store.SaveReview(first with { Phase = Phase.Review, IntervalDays = 4, DueUtc = Now.AddDays(4) }, Grade.Easy, Phase.Learning, Now); // update, not duplicate
        store.SaveQuiz(new QuizResult(Now, 7, 10, false));
        store.SaveQuiz(new QuizResult(Now, 9, 10, true));
        store.SetSetting("lesson", "life");

        var again = new ProgressStore(path);
        Assert.Equal(["bind"], again.ReadLessons());
        var card = Assert.Single(again.ReviewStates()).Value;
        Assert.Equal((Phase.Review, 4), (card.Phase, card.IntervalDays));
        Assert.Equal([("card:bind-1", Phase.New), ("card:bind-1", Phase.Learning)], again.AnswersSince(Now.AddHours(-1)));
        Assert.Empty(again.AnswersSince(Now.AddHours(1)));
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
        Assert.Empty(store.ReviewStates());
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

public sealed class FixedClock(DateTime now) : TimeProvider
{
    public DateTime Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public class StudyStateTests : IDisposable
{
    readonly string path = Path.Combine(Path.GetTempPath(), $"cram-{Guid.NewGuid():N}.db");
    readonly FixedClock clock = new(new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc));
    static readonly ContentLibrary Library = new();

    StudyState Open() => new(Library, new ProgressStore(path), clock);

    [Fact]
    public void Twenty_new_items_a_day_and_answers_are_kept_after_restart()
    {
        var state = Open();
        Assert.Equal(new DueCounts(20, 0, 0), state.Counts());

        var card = state.NextDue(StudyState.IsCardItem)!;
        var changes = 0;
        state.Changed += () => changes++;
        state.Answer(card, Grade.Good);
        state.MarkRead("comp");
        state.SaveQuiz(8, 10, timed: true);
        Assert.Equal(3, changes);
        Assert.Equal(new DueCounts(19, 0, 0), state.Counts()); // its next step is 10 minutes away

        clock.Now = clock.Now.AddMinutes(10);
        var reopened = Open();
        Assert.Equal(new DueCounts(19, 1, 0), reopened.Counts());
        Assert.Equal(card, reopened.NextDue()); // a due learning step comes before anything new
        Assert.True(reopened.IsRead("comp"));
        Assert.Equal(80, reopened.BestQuizPercent);

        reopened.Answer(card, Grade.Good);
        Assert.Equal(Phase.Review, reopened.State(card).Phase);
        clock.Now = clock.Now.AddDays(1);
        Assert.Equal(new DueCounts(20, 0, 1), reopened.Counts());
    }

    [Fact]
    public void The_new_item_limit_is_a_setting()
    {
        var state = Open();
        state.NewPerDay = 2;
        state.Answer(state.NextDue()!, Grade.Easy);
        state.Answer(state.NextDue()!, Grade.Easy);
        Assert.Null(state.NextDue());
        Assert.Equal(2, Open().NewPerDay);
        clock.Now = clock.Now.AddDays(1);
        Assert.Equal(2, state.Counts().New);
    }

    [Fact]
    public void A_learning_step_due_within_twenty_minutes_is_offered_when_nothing_else_is_left()
    {
        var state = Open();
        state.NewPerDay = 1;
        var item = state.NextDue()!;
        state.Answer(item, Grade.Good); // next step in 10 minutes
        Assert.Equal(item, state.NextDue());
        state.Answer(item, Grade.Good); // graduated: tomorrow
        Assert.Null(state.NextDue());
    }

    [Fact]
    public void An_exercise_brings_one_mode_a_day_like_anki_siblings()
    {
        var state = Open();
        var exercise = Library.Exercise("counter-step")!;
        var modes = exercise.ReviewModes.Select(m => state.Item(exercise, m)!).ToList();
        Assert.Equal([Mode.Type, Mode.Gap, Mode.Recall, Mode.Bug], modes.Select(i => i.Mode));

        bool OfThis(ReviewItem i) => i.Exercise == exercise;
        Assert.Equal(1, state.Counts(OfThis).New); // only the first mode is offered
        Assert.Equal(Mode.Type, state.NextDue(OfThis)!.Mode);

        state.Answer(modes[0], Grade.Easy);
        Assert.Null(state.NextDue(OfThis)); // the other modes wait for tomorrow

        clock.Now = clock.Now.AddDays(1);
        Assert.Equal(Mode.Gap, state.NextDue(OfThis)!.Mode);
    }

    [Fact]
    public void A_sprint_takes_code_only_and_never_repeats_an_item()
    {
        var state = Open();
        var used = new HashSet<string>();
        for (var i = 0; i < 5; i++)
        {
            var item = state.NextForSprint(used)!;
            Assert.False(item.IsCard);
            Assert.True(used.Add(item.Id));
            state.Answer(item, Grade.Good);
        }
        state.SaveSprint(5, 5, 4);
        Assert.Equal(4, state.BestSprint(5));
        Assert.Equal(0, state.BestSprint(10));
    }

    [Fact]
    public void Topic_percent_runs_from_zero_to_one_hundred()
    {
        var state = Open();
        Assert.Equal(0, state.TopicPercent("bind"));
        foreach (var item in state.Items.Where(i => i.Topic == "bind"))
            for (var i = 0; i < 3; i++) state.Answer(item, Grade.Easy); // 4, 13, then 44 days: mature
        Assert.Equal(100, state.TopicPercent("bind"));
        Assert.Equal(state.Items.Count(i => i.Topic == "bind"), state.Mature);
    }

    [Fact]
    public void Decks_hold_the_right_cards()
    {
        var state = Open();
        Assert.All(state.Deck("life", new Random(1)), c => Assert.Equal("life", c.Topic));
        Assert.Equal(Library.Cards.Count, state.Deck("all", new Random(1)).Count);
        Assert.Empty(state.Deck("weak", new Random(1)));
        state.Answer(state.Item(Library.Cards[3]), Grade.Again);
        Assert.Equal([Library.Cards[3]], state.Deck("weak", new Random(1)));
    }

    [Fact]
    public void Typing_speed_is_kept()
    {
        var state = Open();
        var item = state.Items.First(i => i.Mode == Mode.Type && !i.IsCard);
        Assert.Null(state.BestTyping(item));
        state.SaveTyping(item, chars: 300, mistakes: 4, ms: 60_000);
        state.SaveTyping(item, chars: 300, mistakes: 1, ms: 90_000);
        Assert.Equal(300, Open().BestTyping(item));
    }

    [Fact]
    public void Current_lesson_is_remembered_and_defaults_to_the_first()
    {
        var state = Open();
        Assert.Equal(Library.Lessons[0].Id, state.CurrentLesson);
        state.CurrentLesson = "forms";
        Assert.Equal("forms", Open().CurrentLesson);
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

    [Fact]
    public void Each_mode_starts_from_its_own_code_and_keeps_its_own_draft()
    {
        var library = new ContentLibrary();
        var exercise = library.Exercise("picker-callback")!;
        var state = new StudyState(library, new ProgressStore(path), TimeProvider.System);
        var picker = exercise.Files.Single(f => f.Name == "Picker.razor");

        Assert.Equal("", state.Code(exercise, Mode.Recall)["Picker.razor"]);
        Assert.Equal(picker.Buggy, state.Code(exercise, Mode.Bug)["Picker.razor"]);
        Assert.Equal(picker.Starter, state.Code(exercise, Mode.Build)["Picker.razor"]);

        state.SaveDraft(exercise, "Picker.razor", "from memory", Mode.Recall);
        Assert.Equal("from memory", state.Code(exercise, Mode.Recall)["Picker.razor"]);
        Assert.Equal(picker.Starter, state.Code(exercise)["Picker.razor"]);
    }

    public void Dispose() => File.Delete(path);
}
