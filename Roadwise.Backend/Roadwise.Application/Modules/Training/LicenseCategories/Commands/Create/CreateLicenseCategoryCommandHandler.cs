using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Create;

public sealed class CreateLicenseCategoryCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateLicenseCategoryCommand, int>
{
    public async Task<int> Handle(CreateLicenseCategoryCommand request, CancellationToken ct)
    {
        var name = request.Name.Trim();

        // Case-insensitive duplicate check (also guarded by the unique index on Name).
        var exists = await ctx.LicenseCategories
            .AnyAsync(x => x.Name.ToLower() == name.ToLower(), ct);

        if (exists)
            throw new RoadwiseConflictException($"Kategorija \"{name}\" već postoji.");

        var category = new LicenseCategoryEntity
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            MinimumAge = request.MinimumAge,
            IsEnabled = request.IsEnabled
        };

        ctx.LicenseCategories.Add(category);
        await ctx.SaveChangesAsync(ct);

        return category.Id;
    }
}
