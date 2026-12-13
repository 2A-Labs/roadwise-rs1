using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts;

/// <summary>
/// The time limit (#43) in one place, so every handler decides "is the time over?" the same way.
/// The server's clock decides, never the browser's.
/// </summary>
public static class TestAttemptTimeLimit
{
    /// <summary>
    /// Extra seconds after the deadline, so the last save and the automatic submit
    /// that the browser sends when the countdown reaches zero still arrive in time.
    /// </summary>
    public const int GraceSeconds = 10;

    /// <summary>Seconds until the deadline (never below 0), or null if there is no time limit.</summary>
    public static int? SecondsLeft(TestAttemptEntity attempt, DateTime nowUtc) =>
        attempt.DeadlineUtc is DateTime deadline
            ? Math.Max(0, (int)Math.Ceiling((deadline - nowUtc).TotalSeconds))
            : null;

    /// <summary>True if the attempt has a time limit and the deadline plus the grace period has passed.</summary>
    public static bool IsOver(TestAttemptEntity attempt, DateTime nowUtc) =>
        attempt.DeadlineUtc is DateTime deadline && nowUtc > deadline.AddSeconds(GraceSeconds);

    /// <summary>
    /// An unfinished attempt whose time is over is handed in with whatever was answered,
    /// as if it had been submitted exactly at the deadline. Returns true if it was closed now.
    /// The caller saves the changes.
    /// </summary>
    public static bool SubmitIfOver(TestAttemptEntity attempt, DateTime nowUtc)
    {
        if (attempt.Status != TestAttemptStatus.InProgress || !IsOver(attempt, nowUtc))
            return false;

        attempt.Status = TestAttemptStatus.Submitted;
        attempt.SubmittedAtUtc = attempt.DeadlineUtc;
        return true;
    }
}
