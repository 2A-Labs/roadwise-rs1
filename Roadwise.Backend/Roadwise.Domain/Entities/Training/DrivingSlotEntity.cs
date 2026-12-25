using Roadwise.Domain.Common;
using Roadwise.Domain.Entities.Identity;

namespace Roadwise.Domain.Entities.Training;

/// <summary>
/// A time when an instructor is available for a driving lesson. Candidates will book these slots.
/// </summary>
public class DrivingSlotEntity : BaseEntity
{
    /// <summary>The instructor (a user with IsInstructor = true).</summary>
    public int InstructorId { get; set; }
    public RoadwiseUserEntity? Instructor { get; set; }

    public DateTime StartsAtUtc { get; set; }

    public DateTime EndsAtUtc { get; set; }
}
