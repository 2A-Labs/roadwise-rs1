using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Update;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Editing and deleting questions of a theory test (#35).</summary>
public class QuestionEditDeleteUnitTests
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

    /// <summary>A draft test with three questions in category "Znakovi" (3 points); category "Raskrsnice" has 5.</summary>
    private static async Task<(int TestId, int SignsId, int IntersectionsId, List<int> QuestionIds)> SeedAsync(DatabaseContext context)
    {
        var test = new TheoryTestEntity { Title = "Probni test", PassPercentage = 80 };
        var signs = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true };
        var intersections = new QuestionCategoryEntity { Name = "Raskrsnice", Points = 5, IsEnabled = true };
        context.TheoryTests.Add(test);
        context.QuestionCategories.AddRange(signs, intersections);
        await context.SaveChangesAsync(CancellationToken.None);

        var create = new CreateQuestionCommandHandler(context);
        var ids = new List<int>();
        for (var i = 1; i <= 3; i++)
        {
            ids.Add(await create.Handle(new CreateQuestionCommand
            {
                TheoryTestId = test.Id,
                QuestionCategoryId = signs.Id,
                Text = $"Pitanje {i}",
                Answers = [new() { Text = "Tačno", IsCorrect = true }, new() { Text = "Netačno" }]
            }, CancellationToken.None));
        }

        return (test.Id, signs.Id, intersections.Id, ids);
    }

    private static UpdateQuestionCommand UpdateCommand(int testId, int id, int categoryId) => new()
    {
        TheoryTestId = testId,
        Id = id,
        QuestionCategoryId = categoryId,
        Text = " Novi tekst ",
        Answers =
        [
            new() { Text = "A", IsCorrect = false },
            new() { Text = "B", IsCorrect = true },
            new() { Text = "C", IsCorrect = true }
        ]
    };

    [Fact]
    public async Task Update_ReplacesAnswers_AndTakesNewCategoryPoints()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, intersectionsId, ids) = await SeedAsync(context);

        await new UpdateQuestionCommandHandler(context)
            .Handle(UpdateCommand(testId, ids[0], intersectionsId), CancellationToken.None);

        // Read again from the "database", as the next request would (the tracked collection still holds the old answers).
        context.ChangeTracker.Clear();
        var question = await context.Questions.Include(x => x.Answers).SingleAsync(x => x.Id == ids[0]);
        Assert.Equal("Novi tekst", question.Text);
        Assert.Equal(5, question.Points);       // points of the new category
        Assert.Equal(1, question.OrderNumber);  // position does not change
        Assert.Equal(new[] { "A", "B", "C" }, question.Answers.OrderBy(a => a.OrderNumber).Select(a => a.Text));

        // The old answers are soft deleted, not gone.
        var deletedAnswers = await context.Answers.IgnoreQueryFilters()
            .CountAsync(a => a.QuestionId == ids[0] && a.IsDeleted);
        Assert.Equal(2, deletedAnswers);
    }

    [Fact]
    public async Task Update_PublishedTest_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, signsId, _, ids) = await SeedAsync(context);
        var test = await context.TheoryTests.SingleAsync(x => x.Id == testId);
        test.Status = TheoryTestStatus.Published;
        await context.SaveChangesAsync(CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new UpdateQuestionCommandHandler(context)
            .Handle(UpdateCommand(testId, ids[0], signsId), CancellationToken.None));
    }

    [Fact]
    public async Task Update_QuestionFromOtherTest_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var (_, signsId, _, ids) = await SeedAsync(context);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => new UpdateQuestionCommandHandler(context)
            .Handle(UpdateCommand(999, ids[0], signsId), CancellationToken.None));
    }

    [Fact]
    public async Task Update_KeepsDisabledCurrentCategory_ButRejectsMovingToDisabledOne()
    {
        using var context = GetInMemoryDbContext();
        var (testId, signsId, intersectionsId, ids) = await SeedAsync(context);
        foreach (var c in await context.QuestionCategories.ToListAsync())
            c.IsEnabled = false;
        await context.SaveChangesAsync(CancellationToken.None);
        var handler = new UpdateQuestionCommandHandler(context);

        await handler.Handle(UpdateCommand(testId, ids[0], signsId), CancellationToken.None); // same category: ok

        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(UpdateCommand(testId, ids[0], intersectionsId), CancellationToken.None));
    }

    [Fact]
    public async Task Delete_SoftDeletes_AndRenumbersRemainingQuestions()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _, ids) = await SeedAsync(context);

        await new DeleteQuestionCommandHandler(context)
            .Handle(new DeleteQuestionCommand { TheoryTestId = testId, Id = ids[0] }, CancellationToken.None);

        var remaining = await context.Questions.OrderBy(x => x.OrderNumber).ToListAsync();
        Assert.Equal(new[] { ids[1], ids[2] }, remaining.Select(x => x.Id));
        Assert.Equal(new[] { 1, 2 }, remaining.Select(x => x.OrderNumber));

        var deleted = await context.Questions.IgnoreQueryFilters().SingleAsync(x => x.Id == ids[0]);
        Assert.True(deleted.IsDeleted);
        Assert.False(await context.Answers.AnyAsync(a => a.QuestionId == ids[0]));
    }

    [Fact]
    public async Task Delete_PublishedTest_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _, ids) = await SeedAsync(context);
        var test = await context.TheoryTests.SingleAsync(x => x.Id == testId);
        test.Status = TheoryTestStatus.Published;
        await context.SaveChangesAsync(CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new DeleteQuestionCommandHandler(context)
            .Handle(new DeleteQuestionCommand { TheoryTestId = testId, Id = ids[0] }, CancellationToken.None));
        Assert.Equal(3, await context.Questions.CountAsync());
    }
}
