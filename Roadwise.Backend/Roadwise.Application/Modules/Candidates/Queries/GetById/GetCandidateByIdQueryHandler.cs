namespace Roadwise.Application.Modules.Candidates.Queries.GetById;

public sealed class GetCandidateByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetCandidateByIdQuery, GetCandidateByIdQueryDto>
{
    public async Task<GetCandidateByIdQueryDto> Handle(GetCandidateByIdQuery request, CancellationToken ct)
    {
        // Only candidates: an instructor must not open admin or instructor accounts here.
        var dto = await ctx.Users
            .AsNoTracking()
            .Where(x => x.Id == request.Id && x.IsCandidate)
            .Select(x => new GetCandidateByIdQueryDto
            {
                Id = x.Id,
                Firstname = x.Firstname,
                Lastname = x.Lastname,
                Email = x.Email,
                Address = x.Address,
                City = x.City,
                IsEnabled = x.IsEnabled,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .FirstOrDefaultAsync(ct);

        return dto ?? throw new RoadwiseNotFoundException($"Kandidat (ID={request.Id}) nije pronađen.");
    }
}
