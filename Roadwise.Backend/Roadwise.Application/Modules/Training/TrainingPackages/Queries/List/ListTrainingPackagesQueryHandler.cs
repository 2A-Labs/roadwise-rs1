namespace Roadwise.Application.Modules.Training.TrainingPackages.Queries.List;

public sealed class ListTrainingPackagesQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListTrainingPackagesQuery, PageResult<ListTrainingPackagesQueryDto>>
{
    public async Task<PageResult<ListTrainingPackagesQueryDto>> Handle(ListTrainingPackagesQuery request, CancellationToken ct)
    {
        var q = ctx.TrainingPackages.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Name.ToLower().Contains(search));
        }

        if (request.LicenseCategoryId is not null)
            q = q.Where(x => x.LicenseCategoryId == request.LicenseCategoryId);

        // ThenBy(Id) makes the order stable for paging.
        var projectedQuery = q.OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new ListTrainingPackagesQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                LicenseCategoryId = x.LicenseCategoryId,
                LicenseCategoryName = x.LicenseCategory!.Name,
                Price = x.Price,
                CurrencyCode = x.Currency!.Code,
                DrivingLessons = x.DrivingLessons,
                TheoryLessons = x.TheoryLessons,
                IsEnabled = x.IsEnabled
            });

        return await PageResult<ListTrainingPackagesQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
