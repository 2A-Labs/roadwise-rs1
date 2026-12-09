namespace Roadwise.Application.Modules.Candidates.Queries.List;

public sealed class ListCandidatesQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListCandidatesQuery, PageResult<ListCandidatesQueryDto>>
{
    public async Task<PageResult<ListCandidatesQueryDto>> Handle(ListCandidatesQuery request, CancellationToken ct)
    {
        // A candidate is a user with the candidate role.
        var q = ctx.Users.AsNoTracking().Where(x => x.IsCandidate);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Firstname.ToLower().Contains(search)
                          || x.Lastname.ToLower().Contains(search)
                          || x.Email.ToLower().Contains(search));
        }

        // ThenBy(Id) makes the order stable for paging.
        var projectedQuery = q.OrderBy(x => x.Lastname)
            .ThenBy(x => x.Firstname)
            .ThenBy(x => x.Id)
            .Select(x => new ListCandidatesQueryDto
            {
                Id = x.Id,
                Firstname = x.Firstname,
                Lastname = x.Lastname,
                Email = x.Email,
                City = x.City,
                IsEnabled = x.IsEnabled
            });

        return await PageResult<ListCandidatesQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
