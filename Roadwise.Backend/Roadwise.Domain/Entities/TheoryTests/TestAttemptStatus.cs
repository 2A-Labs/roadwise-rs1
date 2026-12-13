namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>Lifecycle of a test attempt. A new attempt always starts as InProgress.</summary>
public enum TestAttemptStatus
{
    InProgress = 0,
    Submitted = 1,

    /// <summary>Closed without submitting, because the candidate started another test.</summary>
    Abandoned = 2
}
