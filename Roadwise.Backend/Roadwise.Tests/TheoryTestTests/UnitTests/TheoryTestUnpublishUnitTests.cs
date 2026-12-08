using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.UnpublishTest;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Unpublishing a theory test (#38).</summary>
public class TheoryTestUnpublishUnitTests
{
    private static readonly DateTime PublishedAt = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task<int> AddTestAsync(DatabaseContext context, TheoryTestStatus status)
    {
        var test = new TheoryTestEntity
        {
            Title = "Probni test",
            PassPercentage = 80,
            Status = status,
            PublishedAtUtc = status == TheoryTestStatus.Draft ? null : PublishedAt
        };
        context.TheoryTests.Add(test);
        await context.SaveChangesAsync(CancellationToken.None);
        return test.Id;
    }

    [Fact]
    public async Task Unpublish_Published_SetsUnpublishedAndKeepsPublishedTime()
    {
        using var context = GetInMemoryDbContext();
        var id = await AddTestAsync(context, TheoryTestStatus.Published);

        await new UnpublishTheoryTestCommandHandler(context)
            .Handle(new UnpublishTheoryTestCommand { Id = id }, CancellationToken.None);

        var test = await context.TheoryTests.SingleAsync(x => x.Id == id);
        Assert.Equal(TheoryTestStatus.Unpublished, test.Status);
        Assert.Equal(PublishedAt, test.PublishedAtUtc);
    }

    [Theory]
    [InlineData(TheoryTestStatus.Draft)]
    [InlineData(TheoryTestStatus.Unpublished)]
    public async Task Unpublish_NotPublished_ThrowsConflict(TheoryTestStatus status)
    {
        using var context = GetInMemoryDbContext();
        var id = await AddTestAsync(context, status);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new UnpublishTheoryTestCommandHandler(context)
            .Handle(new UnpublishTheoryTestCommand { Id = id }, CancellationToken.None));

        Assert.Equal(status, (await context.TheoryTests.SingleAsync(x => x.Id == id)).Status);
    }

    [Fact]
    public async Task Unpublish_Missing_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => new UnpublishTheoryTestCommandHandler(context)
            .Handle(new UnpublishTheoryTestCommand { Id = 999 }, CancellationToken.None));
    }
}
