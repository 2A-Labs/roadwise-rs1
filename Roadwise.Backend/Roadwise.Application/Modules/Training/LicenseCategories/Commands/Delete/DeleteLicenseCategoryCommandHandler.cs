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

        // TODO (#11): once training packages exist, block deleting a category that a package uses.

        // Soft delete (see DatabaseContext.ApplyAuditAndSoftDelete): the row stays, IsDeleted = true,
        // and the name becomes free again thanks to the filtered unique index.
        ctx.LicenseCategories.Remove(category);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
