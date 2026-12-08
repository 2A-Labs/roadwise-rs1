using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Update;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Edit and delete rules for theory tests (#33).</summary>
public class TheoryTestEditDeleteUnitTests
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

    private static async Task<int> AddTestAsync(DatabaseContext context, TheoryTestStatus status)
    {
        var test = new TheoryTestEntity { Title = "Probni test", PassPercentage = 80, Status = status };
        context.TheoryTests.Add(test);
        await context.SaveChangesAsync(CancellationToken.None);
        return test.Id;
    }

    [Theory]
    [InlineData(TheoryTestStatus.Draft)]
    [InlineData(TheoryTestStatus.Unpublished)]
    public async Task Update_NotPublished_ChangesTest(TheoryTestStatus status)
    {
        using var context = GetInMemoryDbContext();
        var id = await AddTestAsync(context, status);
        var handler = new UpdateTheoryTestCommandHandler(context);

        await handler.Handle(new UpdateTheoryTestCommand
        {
            Id = id,
            Title = "  Novi naziv ",
            Description = "Novi opis.",
            PassPercentage = 90
        }, CancellationToken.None);

        var test = await context.TheoryTests.SingleAsync(x => x.Id == id);
        Assert.Equal("Novi naziv", test.Title);
        Assert.Equal(90, test.PassPercentage);
        Assert.Equal(status, test.Status); // edit never changes the status
    }

    [Fact]
    public async Task Update_Published_ThrowsConflict_AndChangesNothing()
    {
        using var context = GetInMemoryDbContext();
        var id = await AddTestAsync(context, TheoryTestStatus.Published);
        var handler = new UpdateTheoryTestCommandHandler(context);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => handler.Handle(
            new UpdateTheoryTestCommand { Id = id, Title = "Novi naziv", PassPercentage = 50 },
            CancellationToken.None));

        var test = await context.TheoryTests.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal("Probni test", test.Title);
        Assert.Equal(80, test.PassPercentage);
    }

    [Fact]
    public async Task Update_Missing_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var handler = new UpdateTheoryTestCommandHandler(context);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => handler.Handle(
            new UpdateTheoryTestCommand { Id = 999, Title = "X", PassPercentage = 50 },
            CancellationToken.None));
    }

    [Fact]
    public async Task Delete_Published_IsSoftDeleted()
    {
        // A published test can be deleted too: nothing (e.g. an unfinished attempt) can block it.
        using var context = GetInMemoryDbContext();
        var id = await AddTestAsync(context, TheoryTestStatus.Published);
        var handler = new DeleteTheoryTestCommandHandler(context);

        await handler.Handle(new DeleteTheoryTestCommand { Id = id }, CancellationToken.None);

        Assert.False(await context.TheoryTests.AnyAsync(x => x.Id == id)); // hidden by the query filter
        var row = await context.TheoryTests.IgnoreQueryFilters().SingleAsync(x => x.Id == id);
        Assert.True(row.IsDeleted); // but the row is still in the database
    }
}
