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
}
