using FluentValidation.TestHelper;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>The time limit of a test attempt (#43). The fake clock is moved forward instead of waiting.</summary>
public class TestAttemptTimeLimitUnitTests
{
    private sealed class FakeCurrentUser(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
        public bool IsInstructor => false;
        public bool IsCandidate => true;
    }

    private static readonly FakeCurrentUser Candidate = new(10);
    private static readonly DateTimeOffset StartTime = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>A published test with the given limit and one question; returns the test, question and answer ids.</summary>
    private static async Task<(int TestId, int QuestionId, int AnswerId)> SeedAsync(DatabaseContext context, int? timeLimitMinutes)
    {
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true };
        var test = new TheoryTestEntity
        {
            Title = "Test", PassPercentage = 80, Status = TheoryTestStatus.Published, TimeLimitMinutes = timeLimitMinutes
        };
        context.QuestionCategories.Add(category);
        context.TheoryTests.Add(test);
        await context.SaveChangesAsync(CancellationToken.None);

        var question = new QuestionEntity
        {
            TheoryTestId = test.Id, QuestionCategoryId = category.Id, Text = "Pitanje", Points = 3, OrderNumber = 1,
            Answers = [new() { Text = "A", IsCorrect = true, OrderNumber = 1 }, new() { Text = "B", OrderNumber = 2 }]
        };
        context.Questions.Add(question);
        await context.SaveChangesAsync(CancellationToken.None);

        return (test.Id, question.Id, question.Answers.First().Id);
    }

    private static Task<int> StartAsync(DatabaseContext context, TimeProvider time, int testId) =>
        new StartTestAttemptCommandHandler(context, Candidate, time)
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    private static Task<GetTestAttemptByIdQueryDto> GetAsync(DatabaseContext context, TimeProvider time, int attemptId) =>
        new GetTestAttemptByIdQueryHandler(context, Candidate, time)
            .Handle(new GetTestAttemptByIdQuery { Id = attemptId }, CancellationToken.None);

    [Fact]
    public async Task Start_CopiesTimeLimit_AndGetByIdReturnsSecondsLeft()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _) = await SeedAsync(context, timeLimitMinutes: 30);
        var time = new FakeTimeProvider(StartTime);
        var attemptId = await StartAsync(context, time, testId);

        time.Advance(TimeSpan.FromMinutes(10));
        var dto = await GetAsync(context, time, attemptId);

        Assert.Equal(30, (await context.TestAttempts.SingleAsync()).TimeLimitMinutes);
        Assert.Equal(20 * 60, dto.SecondsLeft);
    }

    [Fact]
    public async Task NoTimeLimit_SecondsLeftIsNull_AndAttemptNeverExpires()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _) = await SeedAsync(context, timeLimitMinutes: null);
        var time = new FakeTimeProvider(StartTime);
        var attemptId = await StartAsync(context, time, testId);

        time.Advance(TimeSpan.FromDays(3));
        var dto = await GetAsync(context, time, attemptId);

        Assert.Null(dto.SecondsLeft);
    }

    [Fact]
    public async Task OwnerChangesLimitLater_StartedAttemptKeepsItsTime()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _) = await SeedAsync(context, timeLimitMinutes: 30);
        var time = new FakeTimeProvider(StartTime);
        var attemptId = await StartAsync(context, time, testId);

        (await context.TheoryTests.SingleAsync()).TimeLimitMinutes = 5;
        await context.SaveChangesAsync(CancellationToken.None);
        var dto = await GetAsync(context, time, attemptId);

        Assert.Equal(30 * 60, dto.SecondsLeft);
    }

    [Fact]
    public async Task GetById_AfterDeadline_SubmitsAtDeadline_AndThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _) = await SeedAsync(context, timeLimitMinutes: 30);
        var time = new FakeTimeProvider(StartTime);
        var attemptId = await StartAsync(context, time, testId);

        time.Advance(TimeSpan.FromHours(2)); // e.g. the tab was closed

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => GetAsync(context, time, attemptId));
        var attempt = await context.TestAttempts.SingleAsync();
        Assert.Equal(TestAttemptStatus.Submitted, attempt.Status);
        Assert.Equal(StartTime.UtcDateTime.AddMinutes(30), attempt.SubmittedAtUtc);
    }

    [Fact]
    public async Task SaveAnswer_WithinGracePeriod_IsAccepted_AfterIt_SubmitsAndThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, questionId, answerId) = await SeedAsync(context, timeLimitMinutes: 30);
        var time = new FakeTimeProvider(StartTime);
        var attemptId = await StartAsync(context, time, testId);
        var handler = new SaveAttemptAnswerCommandHandler(context, Candidate, time);
        var command = new SaveAttemptAnswerCommand { TestAttemptId = attemptId, QuestionId = questionId, AnswerIds = [answerId] };

        // the browser's last save when the countdown reaches zero arrives a few seconds late
        time.Advance(TimeSpan.FromMinutes(30) + TimeSpan.FromSeconds(5));
        await handler.Handle(command, CancellationToken.None);

        time.Advance(TimeSpan.FromSeconds(10)); // now 15 s after the deadline, grace is 10 s
        await Assert.ThrowsAsync<RoadwiseConflictException>(() => handler.Handle(command, CancellationToken.None));

        var attempt = await context.TestAttempts.SingleAsync();
        Assert.Equal(TestAttemptStatus.Submitted, attempt.Status);
        Assert.Single(await context.TestAttemptAnswers.ToListAsync()); // the answer from before the deadline is kept
    }

    [Fact]
    public async Task Submit_TooLate_StillSubmits_ButAtDeadline()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _) = await SeedAsync(context, timeLimitMinutes: 30);
        var time = new FakeTimeProvider(StartTime);
        var attemptId = await StartAsync(context, time, testId);

        time.Advance(TimeSpan.FromMinutes(45));
        await new SubmitTestAttemptCommandHandler(context, Candidate, time)
            .Handle(new SubmitTestAttemptCommand { Id = attemptId }, CancellationToken.None);

        var attempt = await context.TestAttempts.SingleAsync();
        Assert.Equal(TestAttemptStatus.Submitted, attempt.Status);
        Assert.Equal(StartTime.UtcDateTime.AddMinutes(30), attempt.SubmittedAtUtc);
    }

    [Fact]
    public async Task Start_ClosesExpiredAttemptAsSubmitted_AndOthersAsAbandoned()
    {
        using var context = GetInMemoryDbContext();
        var (limitedId, _, _) = await SeedAsync(context, timeLimitMinutes: 30);
        var (unlimitedId, _, _) = await SeedAsync(context, timeLimitMinutes: null);
        var time = new FakeTimeProvider(StartTime);

        var expired = await StartAsync(context, time, limitedId);
        time.Advance(TimeSpan.FromHours(1));
        var open = await StartAsync(context, time, unlimitedId);   // closes "expired": its time is over
        await StartAsync(context, time, limitedId);                 // closes "open": no limit, so Abandoned

        var statuses = await context.TestAttempts.ToDictionaryAsync(x => x.Id, x => x.Status);
        Assert.Equal(TestAttemptStatus.Submitted, statuses[expired]);
        Assert.Equal(TestAttemptStatus.Abandoned, statuses[open]);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(1, true)]
    [InlineData(180, true)]
    [InlineData(0, false)]
    [InlineData(181, false)]
    public void Validator_TimeLimitIsOptional_But1To180(int? minutes, bool isValid)
    {
        var result = new CreateTheoryTestCommandValidator().TestValidate(
            new CreateTheoryTestCommand { Title = "Test", PassPercentage = 80, TimeLimitMinutes = minutes });

        if (isValid)
            result.ShouldNotHaveValidationErrorFor(x => x.TimeLimitMinutes);
        else
            result.ShouldHaveValidationErrorFor(x => x.TimeLimitMinutes);
    }
}
