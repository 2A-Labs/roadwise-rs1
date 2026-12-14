namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetResult;

/// <summary>The result of the current candidate's own submitted attempt (#45).</summary>
public sealed class GetTestAttemptResultQuery : IRequest<GetTestAttemptResultQueryDto>
{
    public required int Id { get; init; }
}
