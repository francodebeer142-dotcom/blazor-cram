using System.Runtime.CompilerServices;

namespace Cram.Sandbox;

/// <summary>
/// Called at the top of every loop body and method in the learner's code (the compiler
/// inserts the calls). Stops runaway recursion before it crashes the app, and stops a loop
/// that has held the app's UI thread too long once the watchdog trips.
/// </summary>
public static class Guard
{
    static volatile bool tripped;

    public static void Tick()
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();
        if (tripped) throw new CodeTookTooLongException();
    }

    /// <summary>Makes the next <see cref="Tick"/> throw, ending the code that holds the thread.</summary>
    public static void Trip() => tripped = true;

    public static void Reset() => tripped = false;
}

public sealed class CodeTookTooLongException()
    : Exception("Your code ran too long without letting the app breathe, so it was stopped. Look for a loop that never ends.");
