using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.List;

public sealed class ListTheoryTestsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<ListTheoryTestsQuery, PageResult<ListTheoryTestsQueryDto>>
{
    public async Task<PageResult<ListTheoryTestsQueryDto>> Handle(ListTheoryTestsQuery request, CancellationToken ct)
    {
        // Admin sees every test; a candidate sees only published ones; everybody else is refused.
        if (!currentUser.IsAdmin && !currentUser.IsCandidate)
            throw new RoadwiseForbiddenException("Samo vlasnik i kandidati mogu pregledati testove.");

        var q = ctx.TheoryTests.AsNoTracking();

        if (!currentUser.IsAdmin)
            q = q.Where(x => x.Status == TheoryTestStatus.Published);
        else if (request.Status is not null)
            q = q.Where(x => x.Status == request.Status);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Title.ToLower().Contains(search));
        }

        // Newest first; ThenBy(Id) keeps paging stable.
        var projectedQuery = q.OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new ListTheoryTestsQueryDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                PassPercentage = x.PassPercentage,
                TimeLimitMinutes = x.TimeLimitMinutes,
                Status = x.Status,
                PublishedAtUtc = x.PublishedAtUtc,
                CreatedAtUtc = x.CreatedAtUtc,
                QuestionCount = ctx.Questions.Count(q => q.TheoryTestId == x.Id)
            });

        return await PageResult<ListTheoryTestsQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
