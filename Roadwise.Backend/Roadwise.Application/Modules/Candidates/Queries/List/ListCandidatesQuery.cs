namespace Roadwise.Application.Modules.Candidates.Queries.List;

public sealed class ListCandidatesQuery : BasePagedQuery<ListCandidatesQueryDto>
{
    /// <summary>Part of the first name, last name or email (optional).</summary>
    public string? Search { get; init; }
}
