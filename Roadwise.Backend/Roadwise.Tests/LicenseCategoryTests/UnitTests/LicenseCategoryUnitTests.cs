using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Training.LicenseCategories.Commands.Create;
using Roadwise.Application.Modules.Training.LicenseCategories.Commands.Update;

namespace Roadwise.Tests.LicenseCategoryTests.UnitTests;

/// <summary>
/// License category handlers against an in-memory database
/// (seeded by StaticDataSeeder: 1 AM, 2 A, 3 B, 4 C, 5 D).
/// </summary>
public class LicenseCategoryUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated(); // the 5 seeded categories
        return context;
    }

    [Fact]
    public async Task Create_NameAlreadyExistsWithDifferentCase_ThrowsConflict()
    {
        // Arrange: "B" is seeded, the request uses lower case and spaces
        using var context = GetInMemoryDbContext();
        var handler = new CreateLicenseCategoryCommandHandler(context);
        var command = new CreateLicenseCategoryCommand { Name = "  b " };

        // Act + Assert
        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.Equal(5, await context.LicenseCategories.CountAsync()); // nothing was added
    }

    [Fact]
    public async Task Update_KeepsOwnName_Succeeds()
    {
        // Arrange: category 3 keeps its own name "B", only the description changes.
        // Without "x.Id != request.Id" in the duplicate check it would conflict with itself.
        using var context = GetInMemoryDbContext();
        var handler = new UpdateLicenseCategoryCommandHandler(context);
        var command = new UpdateLicenseCategoryCommand
        {
            Id = 3,
            Name = "B",
            MinimumAge = 18,
            Description = "Novi opis.",
            IsEnabled = true
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        var category = await context.LicenseCategories.SingleAsync(x => x.Id == 3);
        Assert.Equal("B", category.Name);
        Assert.Equal("Novi opis.", category.Description);
    }
}
