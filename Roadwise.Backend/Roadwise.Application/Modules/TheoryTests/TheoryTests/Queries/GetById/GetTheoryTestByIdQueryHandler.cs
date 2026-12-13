using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.GetById;

public sealed class GetTheoryTestByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetTheoryTestByIdQuery, GetTheoryTestByIdQueryDto>
{
    public async Task<GetTheoryTestByIdQueryDto> Handle(GetTheoryTestByIdQuery request, CancellationToken ct)
    {
        // Same access rule as the list: Admin sees every test, a candidate only published ones.
        if (!currentUser.IsAdmin && !currentUser.IsCandidate)
            throw new RoadwiseForbiddenException("Samo vlasnik i kandidati mogu pregledati testove.");

        var q = ctx.TheoryTests.AsNoTracking().Where(x => x.Id == request.Id);

        // A candidate gets 404 for a draft, so they cannot even tell that it exists.
        if (!currentUser.IsAdmin)
            q = q.Where(x => x.Status == TheoryTestStatus.Published);

        var dto = await q
            .Select(x => new GetTheoryTestByIdQueryDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                PassPercentage = x.PassPercentage,
                TimeLimitMinutes = x.TimeLimitMinutes,
                Status = x.Status,
                PublishedAtUtc = x.PublishedAtUtc,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .FirstOrDefaultAsync(ct);

        return dto ?? throw new RoadwiseNotFoundException($"Test (ID={request.Id}) nije pronađen.");
    }
}
