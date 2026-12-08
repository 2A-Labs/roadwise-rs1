using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Adding questions with answers to a theory test (#34).</summary>
public class QuestionUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task<(int TestId, int CategoryId)> SeedAsync(
        DatabaseContext context, TheoryTestStatus status = TheoryTestStatus.Draft, bool categoryEnabled = true)
    {
        var test = new TheoryTestEntity { Title = "Probni test", PassPercentage = 80, Status = status };
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = categoryEnabled };
        context.TheoryTests.Add(test);
        context.QuestionCategories.Add(category);
        await context.SaveChangesAsync(CancellationToken.None);
        return (test.Id, category.Id);
    }

    private static CreateQuestionCommand ValidCommand(int testId, int categoryId) => new()
    {
        TheoryTestId = testId,
        QuestionCategoryId = categoryId,
        Text = "  Šta znači ovaj znak? ",
        Answers =
        [
            new() { Text = " Stop ", IsCorrect = true },
            new() { Text = "Ustupi prvenstvo", IsCorrect = false },
            new() { Text = "Zabrana parkiranja", IsCorrect = false }
        ]
    };

    [Fact]
    public async Task Create_SavesQuestionWithAnswersInOrder()
    {
        using var context = GetInMemoryDbContext();
        var (testId, categoryId) = await SeedAsync(context);
        var handler = new CreateQuestionCommandHandler(context);

        var firstId = await handler.Handle(ValidCommand(testId, categoryId), CancellationToken.None);
        var secondId = await handler.Handle(ValidCommand(testId, categoryId), CancellationToken.None);

        var first = await context.Questions.Include(x => x.Answers).SingleAsync(x => x.Id == firstId);
        Assert.Equal("Šta znači ovaj znak?", first.Text);
        Assert.Equal(1, first.OrderNumber);
        Assert.Equal(3, first.Points); // copied from the category
        Assert.Equal(3, first.Answers.Count);
        Assert.Equal(new[] { 1, 2, 3 }, first.Answers.OrderBy(a => a.OrderNumber).Select(a => a.OrderNumber));
        Assert.Equal("Stop", first.Answers.Single(a => a.IsCorrect).Text);

        var second = await context.Questions.SingleAsync(x => x.Id == secondId);
        Assert.Equal(2, second.OrderNumber); // goes to the end of the test
    }

    [Fact]
    public async Task Create_PublishedTest_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, categoryId) = await SeedAsync(context, TheoryTestStatus.Published);
        var handler = new CreateQuestionCommandHandler(context);

        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(ValidCommand(testId, categoryId), CancellationToken.None));
        Assert.False(await context.Questions.AnyAsync());
    }

    [Fact]
    public async Task Create_DisabledCategory_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, categoryId) = await SeedAsync(context, categoryEnabled: false);
        var handler = new CreateQuestionCommandHandler(context);

        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(ValidCommand(testId, categoryId), CancellationToken.None));
    }

    [Fact]
    public async Task Create_MissingTest_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var (_, categoryId) = await SeedAsync(context);
        var handler = new CreateQuestionCommandHandler(context);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(
            () => handler.Handle(ValidCommand(999, categoryId), CancellationToken.None));
    }

    [Fact]
    public void Validator_RejectsNoCorrectAnswer_AndWrongAnswerCount()
    {
        var validator = new CreateQuestionCommandValidator();

        var noCorrect = ValidCommand(1, 1);
        noCorrect.Answers.ForEach(a => a.IsCorrect = false);
        Assert.False(validator.Validate(noCorrect).IsValid);

        var oneAnswer = ValidCommand(1, 1);
        oneAnswer.Answers = [new() { Text = "Stop", IsCorrect = true }];
        Assert.False(validator.Validate(oneAnswer).IsValid);

        var fiveAnswers = ValidCommand(1, 1);
        fiveAnswers.Answers.AddRange([new() { Text = "A" }, new() { Text = "B" }]);
        Assert.False(validator.Validate(fiveAnswers).IsValid);

        Assert.True(validator.Validate(ValidCommand(1, 1)).IsValid);
    }

    [Fact]
    public async Task DeleteCategory_UsedByQuestion_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, categoryId) = await SeedAsync(context);
        await new CreateQuestionCommandHandler(context).Handle(ValidCommand(testId, categoryId), CancellationToken.None);
        var handler = new DeleteQuestionCategoryCommandHandler(context);

        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(new DeleteQuestionCategoryCommand { Id = categoryId }, CancellationToken.None));
        Assert.True(await context.QuestionCategories.AnyAsync(x => x.Id == categoryId));
    }
}
