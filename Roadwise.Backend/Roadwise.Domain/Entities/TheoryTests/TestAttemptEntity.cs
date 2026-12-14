using Roadwise.Domain.Common;
using Roadwise.Domain.Entities.Identity;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// One try of a candidate at a published theory test.
/// A candidate can have at most one InProgress attempt (unique index in TestAttemptConfiguration);
/// starting a test abandons the previous unfinished one.
/// The candidate's answers (#41) and the score (#44) will be added by their own issues.
/// </summary>
public class TestAttemptEntity : BaseEntity
{
    /// <summary>The candidate (a user with IsCandidate = true).</summary>
    public int CandidateId { get; set; }
    public RoadwiseUserEntity? Candidate { get; set; }

    public int TheoryTestId { get; set; }
    public TheoryTestEntity? TheoryTest { get; set; }

    public TestAttemptStatus Status { get; set; } = TestAttemptStatus.InProgress;

    public DateTime StartedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }

    /// <summary>
    /// Time limit copied from the test when the attempt starts (null = no limit).
    /// If the owner changes the test later, attempts that already started keep their time.
    /// </summary>
    public int? TimeLimitMinutes { get; set; }

    /// <summary>Points the candidate got (#44). Null until the attempt is submitted.</summary>
    public int? Score { get; set; }

    /// <summary>Sum of the points of all questions at the moment of submitting. Null until submitted.</summary>
    public int? MaxScore { get; set; }

    /// <summary>Pass threshold of the test at the moment of submitting (#45). Null until submitted.</summary>
    public int? PassPercentage { get; set; }

    /// <summary>Score reached the test's pass percentage. Null until submitted.</summary>
    public bool? Passed { get; set; }

    /// <summary>When the time runs out, or null if the attempt has no time limit.</summary>
    public DateTime? DeadlineUtc => TimeLimitMinutes is int minutes ? StartedAtUtc.AddMinutes(minutes) : null;
}
