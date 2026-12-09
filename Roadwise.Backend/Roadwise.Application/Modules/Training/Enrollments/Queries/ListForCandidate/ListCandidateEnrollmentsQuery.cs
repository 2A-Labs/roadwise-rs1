namespace Roadwise.Application.Modules.Training.Enrollments.Queries.ListForCandidate;

/// <summary>All packages a candidate is enrolled in (a candidate has only a few, so no paging).</summary>
public sealed class ListCandidateEnrollmentsQuery : IRequest<List<ListCandidateEnrollmentsQueryDto>>
{
    public required int CandidateId { get; init; }
}
