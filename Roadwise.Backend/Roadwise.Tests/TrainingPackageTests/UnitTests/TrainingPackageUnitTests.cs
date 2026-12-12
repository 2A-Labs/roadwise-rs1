using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Training.LicenseCategories.Commands.Delete;
using Roadwise.Application.Modules.Training.TrainingPackages.Commands.Create;

namespace Roadwise.Tests.TrainingPackageTests.UnitTests;

/// <summary>
/// Training package handlers against an in-memory database
/// (seeded by StaticDataSeeder: license categories 1–5, currency BAM).
/// </summary>
public class TrainingPackageUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated(); // seeded categories and currencies
        return context;
    }

    private static CreateTrainingPackageCommand NewCommand(int licenseCategoryId = 3) => new()
    {
        Name = "B kategorija – standard",
        LicenseCategoryId = licenseCategoryId,
        Price = 1200m,
        CurrencyCode = "BAM",
        DrivingLessons = 35,
        TheoryLessons = 40
    };

    [Fact]
    public async Task Create_ValidPackage_IsSaved()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateTrainingPackageCommandHandler(context);

        int id = await handler.Handle(NewCommand(), CancellationToken.None);

        var package = await context.TrainingPackages.SingleAsync(x => x.Id == id);
        Assert.Equal(3, package.LicenseCategoryId);
        Assert.Equal(1200m, package.Price);
    }

    [Fact]
    public async Task Create_DisabledCategory_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var category = await context.LicenseCategories.SingleAsync(x => x.Id == 4);
        category.IsEnabled = false;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            new CreateTrainingPackageCommandHandler(context).Handle(NewCommand(licenseCategoryId: 4), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteCategory_UsedByPackage_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        await new CreateTrainingPackageCommandHandler(context).Handle(NewCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            new DeleteLicenseCategoryCommandHandler(context).Handle(new DeleteLicenseCategoryCommand { Id = 3 }, CancellationToken.None));
    }
}
