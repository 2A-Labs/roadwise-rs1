using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.TrainingPackages.Commands.Create;

public sealed class CreateTrainingPackageCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateTrainingPackageCommand, int>
{
    public async Task<int> Handle(CreateTrainingPackageCommand request, CancellationToken ct)
    {
        var name = request.Name.Trim();

        // Case-insensitive duplicate check (also guarded by the unique index on Name).
        if (await ctx.TrainingPackages.AnyAsync(x => x.Name.ToLower() == name.ToLower(), ct))
            throw new RoadwiseConflictException($"Paket \"{name}\" već postoji.");

        // The category and the currency must exist and be active.
        if (!await ctx.LicenseCategories.AnyAsync(x => x.Id == request.LicenseCategoryId && x.IsEnabled, ct))
            throw new RoadwiseConflictException("Odabrana kategorija ne postoji ili nije aktivna.");

        var currencyCode = request.CurrencyCode.Trim().ToUpper();
        var currency = await ctx.Currencies
            .FirstOrDefaultAsync(x => x.Code == currencyCode && x.IsEnabled, ct);

        if (currency is null)
            throw new RoadwiseConflictException("Odabrana valuta ne postoji ili nije aktivna.");

        var package = new TrainingPackageEntity
        {
            Name = name,
            LicenseCategoryId = request.LicenseCategoryId,
            Price = request.Price,
            CurrencyId = currency.Id,
            DrivingLessons = request.DrivingLessons,
            TheoryLessons = request.TheoryLessons,
            IsEnabled = request.IsEnabled
        };

        ctx.TrainingPackages.Add(package);
        await ctx.SaveChangesAsync(ct);

        return package.Id;
    }
}
