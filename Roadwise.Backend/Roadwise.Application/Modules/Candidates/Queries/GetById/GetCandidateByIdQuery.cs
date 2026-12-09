namespace Roadwise.Application.Modules.Candidates.Queries.GetById;

public sealed class GetCandidateByIdQuery : IRequest<GetCandidateByIdQueryDto>
{
    public required int Id { get; init; }
}
