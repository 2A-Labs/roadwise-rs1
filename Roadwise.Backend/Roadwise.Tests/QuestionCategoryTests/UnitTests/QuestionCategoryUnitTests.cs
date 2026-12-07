using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Update;

namespace Roadwise.Tests.QuestionCategoryTests.UnitTests;

/// <summary>
/// Question category handlers against an in-memory database
/// (seeded by StaticDataSeeder: 1 Teorija, 2 Raskrsnice, 3 Saobraćajni znakovi, 4 Prva pomoć).
/// </summary>
public class QuestionCategoryUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated(); // the 4 seeded categories
        return context;
    }

    [Fact]
    public async Task Create_NameAlreadyExistsWithDifferentCase_ThrowsConflict()
    {
        // Arrange: "Raskrsnice" is seeded, the request uses different case and spaces
        using var context = GetInMemoryDbContext();
        var handler = new CreateQuestionCategoryCommandHandler(context);
        var command = new CreateQuestionCategoryCommand { Name = "  RASKRSNICE " };

        // Act + Assert
        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.Equal(4, await context.QuestionCategories.CountAsync()); // nothing was added
    }

    [Fact]
    public async Task Update_KeepsOwnName_Succeeds()
    {
        // Arrange: category 2 keeps its own name "Raskrsnice", only the description changes.
        // Without "x.Id != request.Id" in the duplicate check it would conflict with itself.
        using var context = GetInMemoryDbContext();
        var handler = new UpdateQuestionCategoryCommandHandler(context);
        var command = new UpdateQuestionCategoryCommand
        {
            Id = 2,
            Name = "Raskrsnice",
            Description = "Novi opis.",
            IsEnabled = true
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        var category = await context.QuestionCategories.SingleAsync(x => x.Id == 2);
        Assert.Equal("Raskrsnice", category.Name);
        Assert.Equal("Novi opis.", category.Description);
    }
}
