using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.List;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

public class TheoryTestUnitTests
{
    private sealed class FakeCurrentUser(bool isAdmin, bool isCandidate, bool isInstructor = false) : IAppCurrentUser
    {
        public int? UserId => 1;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => isAdmin;
        public bool IsInstructor => isInstructor;
        public bool IsCandidate => isCandidate;
    }

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task SeedDraftAndPublishedAsync(DatabaseContext context)
    {
        context.TheoryTests.AddRange(
            new TheoryTestEntity { Title = "Nacrt", PassPercentage = 80, Status = TheoryTestStatus.Draft },
            new TheoryTestEntity { Title = "Objavljen", PassPercentage = 80, Status = TheoryTestStatus.Published });
        await context.SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Create_AlwaysDraft_TrimsText()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateTheoryTestCommandHandler(context);

        var id = await handler.Handle(new CreateTheoryTestCommand
        {
            Title = "  Probni test  ",
            Description = "   ",
            PassPercentage = 90
        }, CancellationToken.None);

        var test = await context.TheoryTests.SingleAsync(x => x.Id == id);
        Assert.Equal("Probni test", test.Title);
        Assert.Null(test.Description);
        Assert.Equal(TheoryTestStatus.Draft, test.Status);
    }

    [Fact]
    public async Task List_Candidate_SeesOnlyPublished_EvenWhenAskingForDrafts()
    {
        using var context = GetInMemoryDbContext();
        await SeedDraftAndPublishedAsync(context);
        var handler = new ListTheoryTestsQueryHandler(context, new FakeCurrentUser(isAdmin: false, isCandidate: true));

        var result = await handler.Handle(new ListTheoryTestsQuery { Status = TheoryTestStatus.Draft }, CancellationToken.None);

        var test = Assert.Single(result.Items);
        Assert.Equal("Objavljen", test.Title);
    }

    [Fact]
    public async Task List_Admin_SeesAll()
    {
        using var context = GetInMemoryDbContext();
        await SeedDraftAndPublishedAsync(context);
        var handler = new ListTheoryTestsQueryHandler(context, new FakeCurrentUser(isAdmin: true, isCandidate: false));

        var result = await handler.Handle(new ListTheoryTestsQuery(), CancellationToken.None);

        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task List_InstructorOnly_ThrowsForbidden()
    {
        using var context = GetInMemoryDbContext();
        var handler = new ListTheoryTestsQueryHandler(context, new FakeCurrentUser(false, false, isInstructor: true));

        await Assert.ThrowsAsync<RoadwiseForbiddenException>(
            () => handler.Handle(new ListTheoryTestsQuery(), CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validator_PassPercentageOutOfRange_Fails(int percentage)
    {
        var result = new CreateTheoryTestCommandValidator().Validate(
            new CreateTheoryTestCommand { Title = "X", PassPercentage = percentage });
        Assert.False(result.IsValid);
    }
}
