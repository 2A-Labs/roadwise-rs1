using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.List;

public sealed class ListTheoryTestsQueryDto
{
    public required int Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required int PassPercentage { get; init; }

    /// <summary>Time for one attempt in minutes; null = no time limit.</summary>
    public int? TimeLimitMinutes { get; init; }
    public required TheoryTestStatus Status { get; init; }
    public DateTime? PublishedAtUtc { get; init; }
    public required DateTime CreatedAtUtc { get; init; }

    /// <summary>Number of questions; a test without questions cannot be published.</summary>
    public required int QuestionCount { get; init; }
}
