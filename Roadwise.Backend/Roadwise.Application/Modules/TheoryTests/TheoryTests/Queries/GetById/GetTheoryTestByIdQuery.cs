namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.GetById;

public sealed class GetTheoryTestByIdQuery : IRequest<GetTheoryTestByIdQueryDto>
{
    public required int Id { get; init; }
}
