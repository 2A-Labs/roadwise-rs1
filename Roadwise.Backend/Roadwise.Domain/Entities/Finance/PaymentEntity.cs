using Roadwise.Domain.Common;
using Roadwise.Domain.Entities.Training;

namespace Roadwise.Domain.Entities.Finance;

/// <summary>
/// One payment of a candidate for a package they are enrolled in. A package can be paid in several payments.
/// </summary>
public class PaymentEntity : BaseEntity
{
    public int EnrollmentId { get; set; }
    public EnrollmentEntity? Enrollment { get; set; }

    /// <summary>Paid amount in KM.</summary>
    public decimal Amount { get; set; }

    public DateTime PaidAtUtc { get; set; }
}
