namespace Cram.Content;

public enum Grade { Again = 1, Hard = 2, Good = 3, Easy = 4 }

public enum Phase { New = 0, Learning = 1, Review = 2, Relearning = 3 }

/// <summary>
/// Where one review item stands: a flashcard, or one way of practising an exercise.
/// IntervalDays counts once the item has graduated to Review.
/// </summary>
public sealed record ReviewState(
    string ItemId, Phase Phase, int Step, double Ease, int IntervalDays, DateTime DueUtc, int Reps, int Lapses, int Fails)
{
    /// <summary>Anki calls a card mature once its interval reaches 21 days.</summary>
    public bool IsMature => Phase == Phase.Review && IntervalDays >= 21;
}

/// <summary>
/// The schedule Anki uses by default (SM-2 with learning steps), with Anki's default settings:
/// learning steps 1 and 10 minutes, graduating interval 1 day, easy interval 4 days,
/// starting ease 250%, relearning step 10 minutes, easy bonus 130%, hard interval 120%,
/// and a new day starting at 4 am local time. Anki's random spread of intervals ("fuzz") is left out.
/// </summary>
public static class Scheduler
{
    public static readonly TimeSpan[] LearnSteps = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10)];
    public static readonly TimeSpan[] RelearnSteps = [TimeSpan.FromMinutes(10)];
    public const int GraduatingDays = 1;
    public const int EasyDays = 4;
    public const double StartEase = 2.5;
    public const double MinEase = 1.3;
    public const double EasyBonus = 1.3;
    public const double HardFactor = 1.2;
    public const int MaxDays = 36500;
    public const int DayStartsAtHour = 4;

    public static ReviewState New(string itemId) =>
        new(itemId, Phase.New, 0, StartEase, 0, DateTime.MinValue, 0, 0, 0);

    public static ReviewState Apply(ReviewState s, Grade grade, DateTime nowUtc, TimeZoneInfo zone)
    {
        var next = s.Phase switch
        {
            Phase.New or Phase.Learning => Learn(s with { Phase = Phase.Learning }, LearnSteps, grade, nowUtc, zone, GraduatingDays, EasyDays),
            Phase.Relearning => Learn(s, RelearnSteps, grade, nowUtc, zone, s.IntervalDays, s.IntervalDays + 1),
            _ => Review(s, grade, nowUtc, zone),
        };
        return next with { Reps = s.Reps + 1, Fails = s.Fails + (grade == Grade.Again ? 1 : 0) };
    }

    static ReviewState Learn(ReviewState s, TimeSpan[] steps, Grade grade, DateTime now, TimeZoneInfo zone, int goodDays, int easyDays)
    {
        switch (grade)
        {
            case Grade.Again:
                return s with { Step = 0, DueUtc = now + steps[0] };
            case Grade.Hard:
                // Anki: on the first step, Hard waits halfway between the first two steps; later, it repeats the step.
                var wait = s.Step == 0 && steps.Length > 1 ? (steps[0] + steps[1]) / 2 : steps[Math.Min(s.Step, steps.Length - 1)];
                return s with { DueUtc = now + wait };
            case Grade.Good when s.Step + 1 < steps.Length:
                return s with { Step = s.Step + 1, DueUtc = now + steps[s.Step + 1] };
            case Grade.Good:
                return Graduate(s, goodDays, now, zone);
            default:
                return Graduate(s, easyDays, now, zone);
        }
    }

    static ReviewState Graduate(ReviewState s, int days, DateTime now, TimeZoneInfo zone)
    {
        days = Math.Clamp(days, 1, MaxDays);
        return s with { Phase = Phase.Review, Step = 0, IntervalDays = days, DueUtc = DueOn(now, days, zone) };
    }

    static ReviewState Review(ReviewState s, Grade grade, DateTime now, TimeZoneInfo zone)
    {
        if (grade == Grade.Again)
        {
            // Anki's default "new interval" after a lapse is 0%: once relearned, the card comes back after 1 day.
            return s with
            {
                Phase = Phase.Relearning, Step = 0, Lapses = s.Lapses + 1,
                Ease = Math.Max(MinEase, s.Ease - 0.2), IntervalDays = 1, DueUtc = now + RelearnSteps[0],
            };
        }

        var late = Math.Max(0, DayNumber(now, zone) - DayNumber(s.DueUtc, zone));
        var ivl = s.IntervalDays;
        var hard = Math.Max(ivl + 1, (int)(ivl * HardFactor));
        var good = Math.Max(hard + 1, (int)((ivl + late / 2.0) * s.Ease));
        var easy = Math.Max(good + 1, (int)((ivl + late) * s.Ease * EasyBonus));
        var (days, ease) = grade switch
        {
            Grade.Hard => (hard, Math.Max(MinEase, s.Ease - 0.15)),
            Grade.Good => (good, s.Ease),
            _ => (easy, s.Ease + 0.15),
        };
        days = Math.Min(days, MaxDays);
        return s with { IntervalDays = days, Ease = ease, DueUtc = DueOn(now, days, zone) };
    }

    /// <summary>The wait a button would give, for the label under it: "1m", "10m", "1d", "4d".</summary>
    public static string Preview(ReviewState s, Grade grade, DateTime nowUtc, TimeZoneInfo zone)
    {
        var next = Apply(s, grade, nowUtc, zone);
        if (next.Phase == Phase.Review) return Span(next.IntervalDays);
        var wait = next.DueUtc - nowUtc;
        return wait.TotalMinutes < 60 ? $"{Math.Max(1, (int)Math.Round(wait.TotalMinutes))}m" : $"{(int)Math.Round(wait.TotalHours)}h";
    }

    static string Span(int days) => days switch
    {
        < 30 => $"{days}d",
        < 365 => $"{Math.Round(days / 30.0, 1)}mo",
        _ => $"{Math.Round(days / 365.0, 1)}y",
    };

    /// <summary>Due now: a learning step whose time has come, or a review item due today or earlier.</summary>
    public static bool IsDue(ReviewState s, DateTime nowUtc, TimeZoneInfo zone) => s.Phase switch
    {
        Phase.New => false,
        Phase.Learning or Phase.Relearning => s.DueUtc <= nowUtc,
        _ => DayNumber(s.DueUtc, zone) <= DayNumber(nowUtc, zone),
    };

    /// <summary>The study day a moment falls in: local days that begin at 4 am.</summary>
    public static int DayNumber(DateTime utc, TimeZoneInfo zone)
    {
        if (utc == DateTime.MinValue) return int.MinValue;
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone).AddHours(-DayStartsAtHour);
        return DateOnly.FromDateTime(local).DayNumber;
    }

    /// <summary>When today's study day began (4 am local), in UTC.</summary>
    public static DateTime DayStartUtc(DateTime nowUtc, TimeZoneInfo zone) => DueOn(nowUtc, 0, zone);

    /// <summary>The start (4 am local) of the study day <paramref name="days"/> after today, in UTC.</summary>
    static DateTime DueOn(DateTime now, int days, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), zone).AddHours(-DayStartsAtHour);
        var start = DateTime.SpecifyKind(local.Date.AddDays(days).AddHours(DayStartsAtHour), DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(start)) start = start.AddMinutes(30); // a clock change skipped 4 am
        return TimeZoneInfo.ConvertTimeToUtc(start, zone);
    }
}
