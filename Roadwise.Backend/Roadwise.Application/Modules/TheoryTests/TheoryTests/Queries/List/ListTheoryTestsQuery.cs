using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.List;

public sealed class ListTheoryTestsQuery : BasePagedQuery<ListTheoryTestsQueryDto>
{
    /// <summary>Part of the title (optional).</summary>
    public string? Search { get; init; }

    /// <summary>Only tests in this status (optional). Ignored for candidates: they always get Published.</summary>
    public TheoryTestStatus? Status { get; init; }
}
