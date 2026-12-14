using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.List;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Test history of a candidate (#46): own submitted attempts, newest first, paged.</summary>
public class TestAttemptHistoryUnitTests
{
    private sealed class FakeCurrentUser(int userId, bool isCandidate = true) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => !isCandidate;
        public bool IsInstructor => false;
        public bool IsCandidate => isCandidate;
    }

    private static readonly FakeCurrentUser Candidate = new(10);
    private static readonly FakeCurrentUser OtherCandidate = new(11);
    private static readonly DateTimeOffset StartTime = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>Two published tests, each with one question (2 points); the second has a 30-minute limit.</summary>
    private sealed record Seed(int TestA, int QuestionA, int CorrectA, int TestB);

    private static async Task<Seed> SeedAsync(DatabaseContext context)
    {
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 2, IsEnabled = true };
        var a = new TheoryTestEntity { Title = "Test A", PassPercentage = 50, Status = TheoryTestStatus.Published };
        var b = new TheoryTestEntity { Title = "Test B", PassPercentage = 50, Status = TheoryTestStatus.Published, TimeLimitMinutes = 30 };
        context.QuestionCategories.Add(category);
        context.TheoryTests.AddRange(a, b);
        await context.SaveChangesAsync(CancellationToken.None);

        QuestionEntity Question(TheoryTestEntity test) => new()
        {
            TheoryTestId = test.Id, QuestionCategoryId = category.Id, Text = "Pitanje", Points = 2, OrderNumber = 1,
            Answers = [new() { Text = "Tačno", IsCorrect = true, OrderNumber = 1 }, new() { Text = "Netačno", OrderNumber = 2 }]
        };
        var qa = Question(a);
        context.Questions.AddRange(qa, Question(b));
        await context.SaveChangesAsync(CancellationToken.None);

        return new Seed(a.Id, qa.Id, qa.Answers.Single(x => x.IsCorrect).Id, b.Id);
    }

    private static Task<int> StartAsync(DatabaseContext context, IAppCurrentUser user, TimeProvider time, int testId) =>
        new StartTestAttemptCommandHandler(context, user, time)
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    private static Task SubmitAsync(DatabaseContext context, IAppCurrentUser user, TimeProvider time, int attemptId) =>
        new SubmitTestAttemptCommandHandler(context, user, time)
            .Handle(new SubmitTestAttemptCommand { Id = attemptId }, CancellationToken.None);

    private static Task<PageResult<ListMyTestAttemptsQueryDto>> ListAsync(
        DatabaseContext context, IAppCurrentUser user, TimeProvider time, int pageSize = 10) =>
        new ListMyTestAttemptsQueryHandler(context, user, time).Handle(new ListMyTestAttemptsQuery
        {
            Paging = new PageRequest { Page = 1, PageSize = pageSize }
        }, CancellationToken.None);

    [Fact]
    public async Task List_OnlyOwnSubmittedAttempts_NewestFirst_WithResult()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);

        var first = await StartAsync(context, Candidate, time, s.TestA);
        await new SaveAttemptAnswerCommandHandler(context, Candidate, time).Handle(new SaveAttemptAnswerCommand
        {
            TestAttemptId = first, QuestionId = s.QuestionA, AnswerIds = [s.CorrectA]
        }, CancellationToken.None);
        await SubmitAsync(context, Candidate, time, first);

        time.Advance(TimeSpan.FromMinutes(10));
        var second = await StartAsync(context, Candidate, time, s.TestA);
        await SubmitAsync(context, Candidate, time, second);

        time.Advance(TimeSpan.FromMinutes(10));
        await StartAsync(context, Candidate, time, s.TestA);   // still running: not in the history
        var others = await StartAsync(context, OtherCandidate, time, s.TestA);
        await SubmitAsync(context, OtherCandidate, time, others); // someone else's

        var page = await ListAsync(context, Candidate, time);

        Assert.Equal(new[] { second, first }, page.Items.Select(x => x.Id));
        var latest = page.Items[0];
        Assert.Equal((0, 2, 0, false), (latest.Score, latest.MaxScore, latest.Percentage, latest.Passed));
        var older = page.Items[1];
        Assert.Equal((2, 100, true, "Test A"), (older.Score, older.Percentage, older.Passed, older.TheoryTestTitle));
    }

    [Fact]
    public async Task List_AbandonedAttemptsAreNotShown()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        await StartAsync(context, Candidate, time, s.TestA);
        await StartAsync(context, Candidate, time, s.TestA); // closes the first as Abandoned

        var page = await ListAsync(context, Candidate, time);

        Assert.Empty(page.Items);
    }


    [Fact]
    public async Task List_IsPaged()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        for (var i = 0; i < 3; i++)
        {
            var id = await StartAsync(context, Candidate, time, s.TestA);
            await SubmitAsync(context, Candidate, time, id);
            time.Advance(TimeSpan.FromMinutes(1));
        }

        var page = await ListAsync(context, Candidate, time, pageSize: 2);

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalItems);
        Assert.Equal(2, page.TotalPages);
    }

    [Fact]
    public async Task List_ExpiredUnfinishedAttempt_IsSubmittedAndShown()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await StartAsync(context, Candidate, time, s.TestB); // 30-minute limit

        time.Advance(TimeSpan.FromHours(2)); // the candidate closed the tab and came back much later
        var page = await ListAsync(context, Candidate, time);

        Assert.Equal(id, Assert.Single(page.Items).Id);
        Assert.Equal(TestAttemptStatus.Submitted, (await context.TestAttempts.SingleAsync(x => x.Id == id)).Status);
    }

    [Fact]
    public async Task List_ByNonCandidate_ThrowsForbidden()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<RoadwiseForbiddenException>(() =>
            ListAsync(context, new FakeCurrentUser(1, isCandidate: false), new FakeTimeProvider(StartTime)));
    }

    [Fact]
    public async Task List_AttemptSubmittedBeforeResultsWereSaved_IsNotShown()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        // an old row: submitted and scored, but without the pass threshold, so its result page cannot open
        context.TestAttempts.Add(new TestAttemptEntity
        {
            CandidateId = 10, TheoryTestId = s.TestA, Status = TestAttemptStatus.Submitted,
            StartedAtUtc = StartTime.UtcDateTime, SubmittedAtUtc = StartTime.UtcDateTime, Score = 2, MaxScore = 2, Passed = true
        });
        await context.SaveChangesAsync(CancellationToken.None);

        var page = await ListAsync(context, Candidate, new FakeTimeProvider(StartTime));

        Assert.Empty(page.Items);
    }
}
