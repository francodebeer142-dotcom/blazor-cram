using Cram.Content;

namespace Cram.UI.Shared;

/// <summary>
/// How a try at a code item went. Finished means the learner is done with it (passed, or
/// looked at the answer); Suggested is the button the review screens put first.
/// </summary>
public sealed record Attempt(bool Passed, bool Revealed, Grade Suggested)
{
    public bool Finished => Passed || Revealed;
}
