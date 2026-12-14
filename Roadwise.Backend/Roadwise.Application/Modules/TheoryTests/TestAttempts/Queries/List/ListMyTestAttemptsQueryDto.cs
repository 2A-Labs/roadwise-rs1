namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.List;

public sealed class ListMyTestAttemptsQueryDto
{
    public required int Id { get; init; }
    public required int TheoryTestId { get; init; }
    public required string TheoryTestTitle { get; init; }
    public required DateTime SubmittedAtUtc { get; init; }
    public required int Score { get; init; }
    public required int MaxScore { get; init; }

    /// <summary>Score in percent, rounded down (the same as on the result page).</summary>
    public required int Percentage { get; init; }
    public required bool Passed { get; init; }
}
