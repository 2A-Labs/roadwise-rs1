namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Delete;

public sealed class DeleteLicenseCategoryCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteLicenseCategoryCommand, Unit>
{
    public async Task<Unit> Handle(DeleteLicenseCategoryCommand request, CancellationToken ct)
    {
        var category = await ctx.LicenseCategories
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.Id}) nije pronađena.");

        // Packages keep pointing to their category, so a category in use cannot be deleted.
        var isInUse = await ctx.TrainingPackages.AnyAsync(x => x.LicenseCategoryId == request.Id, ct);

        if (isInUse)
            throw new RoadwiseConflictException("Kategorija se koristi u paketima obuke i ne može se obrisati. Možete je onemogućiti.");

        // Soft delete (see DatabaseContext.ApplyAuditAndSoftDelete): the row stays, IsDeleted = true,
        // and the name becomes free again thanks to the filtered unique index.
        ctx.LicenseCategories.Remove(category);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
