namespace Cram.Content;

public enum Grade { Again = 1, Hard = 2, Good = 3 }

/// <summary>Where a card stands: its box (1–5) and when it is next due.</summary>
public sealed record CardState(string CardId, int Box, DateTime DueUtc);

/// <summary>
/// Five-box Leitner schedule, the same as the web page: Again sends a card to box 1,
/// Hard keeps its box, Good moves it up one. Box 1 is due at once; then 1, 2, 4, 8 days.
/// </summary>
public static class Scheduler
{
    public const int Boxes = 5;
    static readonly TimeSpan[] Gap = [TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromDays(1), TimeSpan.FromDays(2), TimeSpan.FromDays(4), TimeSpan.FromDays(8)];

    public static CardState New(string cardId) => new(cardId, 1, DateTime.MinValue);

    public static CardState Apply(CardState state, Grade grade, DateTime nowUtc)
    {
        var box = grade switch
        {
            Grade.Again => 1,
            Grade.Hard => Math.Max(1, state.Box),
            _ => Math.Min(Boxes, state.Box + 1),
        };
        return state with { Box = box, DueUtc = nowUtc + Gap[box] };
    }

    public static bool IsDue(CardState state, DateTime nowUtc) => state.DueUtc <= nowUtc;
}
