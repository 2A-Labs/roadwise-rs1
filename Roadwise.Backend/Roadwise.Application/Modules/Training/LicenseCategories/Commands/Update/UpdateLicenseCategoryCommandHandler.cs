namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Update;

public sealed class UpdateLicenseCategoryCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateLicenseCategoryCommand, Unit>
{
    public async Task<Unit> Handle(UpdateLicenseCategoryCommand request, CancellationToken ct)
    {
        var category = await ctx.LicenseCategories
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.Id}) nije pronađena.");

        var name = request.Name.Trim();

        // Another category (not this one) must not already use the name.
        var exists = await ctx.LicenseCategories
            .AnyAsync(x => x.Id != request.Id && x.Name.ToLower() == name.ToLower(), ct);

        if (exists)
            throw new RoadwiseConflictException($"Kategorija \"{name}\" već postoji.");

        category.Name = name;
        category.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        category.MinimumAge = request.MinimumAge;
        category.IsEnabled = request.IsEnabled;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
