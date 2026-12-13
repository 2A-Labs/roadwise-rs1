using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Starting and loading a test attempt (#40).</summary>
public class TestAttemptUnitTests
{
    private const int CandidateId = 10;
    private const int OtherCandidateId = 11;

    private sealed class FakeCurrentUser(int userId, bool isCandidate = true, bool isAdmin = false) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => isAdmin;
        public bool IsInstructor => false;
        public bool IsCandidate => isCandidate;
    }

    private static readonly FakeCurrentUser Candidate = new(CandidateId);
    private static readonly FakeCurrentUser OtherCandidate = new(OtherCandidateId);
    private static readonly FakeCurrentUser Admin = new(1, isCandidate: false, isAdmin: true);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>Two published tests (the first with two questions, added in reverse order) and a draft test.</summary>
    private static async Task<(int PublishedId, int DraftId, int SecondPublishedId)> SeedAsync(DatabaseContext context)
    {
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true };
        var published = new TheoryTestEntity { Title = "Objavljen", PassPercentage = 80, Status = TheoryTestStatus.Published };
        var draft = new TheoryTestEntity { Title = "Nacrt", PassPercentage = 80, Status = TheoryTestStatus.Draft };
        var second = new TheoryTestEntity { Title = "Drugi objavljen", PassPercentage = 80, Status = TheoryTestStatus.Published };
        context.QuestionCategories.Add(category);
        context.TheoryTests.AddRange(published, draft, second);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Questions.AddRange(
            new QuestionEntity
            {
                TheoryTestId = published.Id, QuestionCategoryId = category.Id, Text = "Drugo", Points = 3, OrderNumber = 2,
                Answers = [new() { Text = "B2", IsCorrect = true, OrderNumber = 2 }, new() { Text = "B1", OrderNumber = 1 }]
            },
            new QuestionEntity
            {
                TheoryTestId = published.Id, QuestionCategoryId = category.Id, Text = "Prvo", Points = 3, OrderNumber = 1,
                Answers = [new() { Text = "A1", IsCorrect = true, OrderNumber = 1 }, new() { Text = "A2", OrderNumber = 2 }]
            });
        await context.SaveChangesAsync(CancellationToken.None);

        return (published.Id, draft.Id, second.Id);
    }

    private static Task<int> StartAsync(DatabaseContext context, IAppCurrentUser user, int testId) =>
        new StartTestAttemptCommandHandler(context, user, new FakeTimeProvider())
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    [Fact]
    public async Task Start_PublishedTest_CreatesInProgressAttemptForCandidate()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, _) = await SeedAsync(context);

        var id = await StartAsync(context, Candidate, publishedId);

        var attempt = await context.TestAttempts.SingleAsync(x => x.Id == id);
        Assert.Equal(CandidateId, attempt.CandidateId);
        Assert.Equal(publishedId, attempt.TheoryTestId);
        Assert.Equal(TestAttemptStatus.InProgress, attempt.Status);
        Assert.Null(attempt.SubmittedAtUtc);
    }

    [Fact]
    public async Task Start_DraftOrMissingTest_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var (_, draftId, _) = await SeedAsync(context);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => StartAsync(context, Candidate, draftId));
        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => StartAsync(context, Candidate, 999));
    }

    [Fact]
    public async Task Start_ByAdmin_ThrowsForbidden()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, _) = await SeedAsync(context);

        await Assert.ThrowsAsync<RoadwiseForbiddenException>(() => StartAsync(context, Admin, publishedId));
    }




    [Fact]
    public async Task GetById_ReturnsQuestionsAndAnswersInOrder()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, _) = await SeedAsync(context);
        var id = await StartAsync(context, Candidate, publishedId);

        var dto = await new GetTestAttemptByIdQueryHandler(context, Candidate, new FakeTimeProvider())
            .Handle(new GetTestAttemptByIdQuery { Id = id }, CancellationToken.None);

        Assert.Equal("Objavljen", dto.TheoryTestTitle);
        Assert.Equal(new[] { "Prvo", "Drugo" }, dto.Questions.Select(q => q.Text));
        Assert.Equal(new[] { "B1", "B2" }, dto.Questions[1].Answers.Select(a => a.Text));
        Assert.Equal("Znakovi", dto.Questions[0].QuestionCategoryName);
    }

    [Fact]
    public async Task Start_ClosesAllOtherUnfinishedAttemptsOfThisCandidate()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, secondId) = await SeedAsync(context);
        var first = await StartAsync(context, Candidate, publishedId);
        var sameTestAgain = await StartAsync(context, Candidate, publishedId);
        var otherTest = await StartAsync(context, Candidate, secondId);

        var statuses = await context.TestAttempts.ToDictionaryAsync(x => x.Id, x => x.Status);
        Assert.Equal(TestAttemptStatus.Abandoned, statuses[first]);
        Assert.Equal(TestAttemptStatus.Abandoned, statuses[sameTestAgain]);
        Assert.Equal(TestAttemptStatus.InProgress, statuses[otherTest]);
    }

    [Fact]
    public async Task Start_DoesNotCloseOtherCandidatesAttempts()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, _) = await SeedAsync(context);
        var others = await StartAsync(context, OtherCandidate, publishedId);

        await StartAsync(context, Candidate, publishedId);

        var other = await context.TestAttempts.SingleAsync(x => x.Id == others);
        Assert.Equal(TestAttemptStatus.InProgress, other.Status);
    }

    [Fact]
    public async Task GetById_OtherCandidatesAttempt_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, _) = await SeedAsync(context);
        var id = await StartAsync(context, Candidate, publishedId);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() =>
            new GetTestAttemptByIdQueryHandler(context, OtherCandidate, new FakeTimeProvider())
                .Handle(new GetTestAttemptByIdQuery { Id = id }, CancellationToken.None));
    }

    [Fact]
    public async Task GetById_AttemptClosedByNewStart_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (publishedId, _, secondId) = await SeedAsync(context);
        var oldId = await StartAsync(context, Candidate, publishedId);
        await StartAsync(context, Candidate, secondId);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            new GetTestAttemptByIdQueryHandler(context, Candidate, new FakeTimeProvider())
                .Handle(new GetTestAttemptByIdQuery { Id = oldId }, CancellationToken.None));
    }
}
