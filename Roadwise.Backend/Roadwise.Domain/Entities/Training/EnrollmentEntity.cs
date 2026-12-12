using Roadwise.Domain.Common;
using Roadwise.Domain.Entities.Identity;

namespace Roadwise.Domain.Entities.Training;

/// <summary>
/// A candidate is enrolled in a training package. Payments and driving lessons will belong to an enrollment.
/// </summary>
public class EnrollmentEntity : BaseEntity
{
    /// <summary>The candidate (a user with IsCandidate = true).</summary>
    public int CandidateId { get; set; }
    public RoadwiseUserEntity? Candidate { get; set; }

    public int TrainingPackageId { get; set; }
    public TrainingPackageEntity? TrainingPackage { get; set; }

    /// <summary>
    /// Price copied from the package when the candidate is enrolled.
    /// If the package price changes later, this candidate still pays the old price.
    /// </summary>
    public decimal Price { get; set; }

    public DateTime EnrolledAtUtc { get; set; }
}
