namespace Roadwise.Application.Modules.Training.LicenseCategories.Queries.List;

public sealed class ListLicenseCategoriesQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListLicenseCategoriesQuery, PageResult<ListLicenseCategoriesQueryDto>>
{
    public async Task<PageResult<ListLicenseCategoriesQueryDto>> Handle(ListLicenseCategoriesQuery request, CancellationToken ct)
    {
        var q = ctx.LicenseCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Name.ToLower().Contains(search));
        }

        if (request.IsEnabled is not null)
            q = q.Where(x => x.IsEnabled == request.IsEnabled);

        // ThenBy(Id) makes the order stable for paging.
        var projectedQuery = q.OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new ListLicenseCategoriesQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                MinimumAge = x.MinimumAge,
                IsEnabled = x.IsEnabled
            });

        return await PageResult<ListLicenseCategoriesQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
