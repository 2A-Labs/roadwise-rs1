using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.PublishTest;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Publishing a theory test (#37).</summary>
public class TheoryTestPublishUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private static DatabaseContext GetInMemoryDbContext(TimeProvider clock)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, clock);
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task<int> AddTestAsync(DatabaseContext context, TheoryTestStatus status, bool withQuestion)
    {
        var test = new TheoryTestEntity { Title = "Probni test", PassPercentage = 80, Status = status };
        context.TheoryTests.Add(test);
        if (withQuestion)
        {
            context.Questions.Add(new QuestionEntity
            {
                TheoryTest = test,
                QuestionCategory = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true },
                Text = "Pitanje",
                Points = 3,
                OrderNumber = 1
            });
        }
        await context.SaveChangesAsync(CancellationToken.None);
        return test.Id;
    }

    [Theory]
    [InlineData(TheoryTestStatus.Draft)]
    [InlineData(TheoryTestStatus.Unpublished)]
    public async Task Publish_WithQuestions_SetsStatusAndTime(TheoryTestStatus status)
    {
        var clock = new FakeTimeProvider(Now);
        using var context = GetInMemoryDbContext(clock);
        var id = await AddTestAsync(context, status, withQuestion: true);

        await new PublishTheoryTestCommandHandler(context, clock)
            .Handle(new PublishTheoryTestCommand { Id = id }, CancellationToken.None);

        var test = await context.TheoryTests.SingleAsync(x => x.Id == id);
        Assert.Equal(TheoryTestStatus.Published, test.Status);
        Assert.Equal(Now.UtcDateTime, test.PublishedAtUtc);
    }

    [Fact]
    public async Task Publish_WithoutQuestions_ThrowsConflict()
    {
        var clock = new FakeTimeProvider(Now);
        using var context = GetInMemoryDbContext(clock);
        var id = await AddTestAsync(context, TheoryTestStatus.Draft, withQuestion: false);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new PublishTheoryTestCommandHandler(context, clock)
            .Handle(new PublishTheoryTestCommand { Id = id }, CancellationToken.None));

        Assert.Equal(TheoryTestStatus.Draft, (await context.TheoryTests.SingleAsync(x => x.Id == id)).Status);
    }

    [Fact]
    public async Task Publish_AlreadyPublished_ThrowsConflict()
    {
        var clock = new FakeTimeProvider(Now);
        using var context = GetInMemoryDbContext(clock);
        var id = await AddTestAsync(context, TheoryTestStatus.Published, withQuestion: true);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new PublishTheoryTestCommandHandler(context, clock)
            .Handle(new PublishTheoryTestCommand { Id = id }, CancellationToken.None));
    }

    [Fact]
    public async Task Publish_Missing_ThrowsNotFound()
    {
        var clock = new FakeTimeProvider(Now);
        using var context = GetInMemoryDbContext(clock);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => new PublishTheoryTestCommandHandler(context, clock)
            .Handle(new PublishTheoryTestCommand { Id = 999 }, CancellationToken.None));
    }
}
