namespace Roadwise.Application.Modules.Training.Enrollments.Queries.ListForCandidate;

public sealed class ListCandidateEnrollmentsQueryDto
{
    public required int Id { get; init; }
    public required int TrainingPackageId { get; init; }
    public required string TrainingPackageName { get; init; }
    public required string LicenseCategoryName { get; init; }
    public required decimal Price { get; init; }
    /// <summary>Sum of all payments for this enrollment.</summary>
    public required decimal PaidAmount { get; init; }
    public required string CurrencyCode { get; init; }
    public required DateTime EnrolledAtUtc { get; init; }
}
