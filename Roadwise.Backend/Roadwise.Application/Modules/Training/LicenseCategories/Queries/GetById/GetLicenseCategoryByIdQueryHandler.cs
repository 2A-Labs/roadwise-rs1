namespace Roadwise.Application.Modules.Training.LicenseCategories.Queries.GetById;

public sealed class GetLicenseCategoryByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetLicenseCategoryByIdQuery, GetLicenseCategoryByIdQueryDto>
{
    public async Task<GetLicenseCategoryByIdQueryDto> Handle(GetLicenseCategoryByIdQuery request, CancellationToken ct)
    {
        var dto = await ctx.LicenseCategories
            .AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new GetLicenseCategoryByIdQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                MinimumAge = x.MinimumAge,
                IsEnabled = x.IsEnabled
            })
            .FirstOrDefaultAsync(ct);

        return dto ?? throw new RoadwiseNotFoundException($"Kategorija (ID={request.Id}) nije pronađena.");
    }
}
