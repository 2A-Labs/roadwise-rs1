namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;

/// <summary>An unfinished attempt of the current candidate, with the questions of its test.</summary>
public sealed class GetTestAttemptByIdQuery : IRequest<GetTestAttemptByIdQueryDto>
{
    public required int Id { get; init; }
}
