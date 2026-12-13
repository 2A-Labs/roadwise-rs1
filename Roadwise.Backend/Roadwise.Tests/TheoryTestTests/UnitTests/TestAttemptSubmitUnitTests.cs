using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Submitting a test attempt (#42).</summary>
public class TestAttemptSubmitUnitTests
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
    private static readonly FakeCurrentUser OtherCandidate = new(11);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>Two published tests, each with one question (two answers).</summary>
    private static async Task<(int TestId, int QuestionId, int AnswerId, int OtherTestId)> SeedAsync(DatabaseContext context)
    {
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true };
        var test = new TheoryTestEntity { Title = "Prvi", PassPercentage = 80, Status = TheoryTestStatus.Published };
        var otherTest = new TheoryTestEntity { Title = "Drugi", PassPercentage = 80, Status = TheoryTestStatus.Published };
        context.QuestionCategories.Add(category);
        context.TheoryTests.AddRange(test, otherTest);
        await context.SaveChangesAsync(CancellationToken.None);

        var question = new QuestionEntity
        {
            TheoryTestId = test.Id, QuestionCategoryId = category.Id, Text = "Pitanje", Points = 3, OrderNumber = 1,
            Answers = [new() { Text = "A", IsCorrect = true, OrderNumber = 1 }, new() { Text = "B", OrderNumber = 2 }]
        };
        context.Questions.Add(question);
        await context.SaveChangesAsync(CancellationToken.None);

        return (test.Id, question.Id, question.Answers.First().Id, otherTest.Id);
    }

    private static Task<int> StartAsync(DatabaseContext context, int testId) =>
        new StartTestAttemptCommandHandler(context, Candidate, new FakeTimeProvider())
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    private static Task SubmitAsync(DatabaseContext context, IAppCurrentUser user, int attemptId, TimeProvider? time = null) =>
        new SubmitTestAttemptCommandHandler(context, user, time ?? new FakeTimeProvider())
            .Handle(new SubmitTestAttemptCommand { Id = attemptId }, CancellationToken.None);

    [Fact]
    public async Task Submit_SetsStatusAndTime_EvenWithUnansweredQuestions()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _, _) = await SeedAsync(context);
        var attemptId = await StartAsync(context, testId);
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 13, 10, 30, 0, TimeSpan.Zero));

        await SubmitAsync(context, Candidate, attemptId, time);

        var attempt = await context.TestAttempts.SingleAsync(x => x.Id == attemptId);
        Assert.Equal(TestAttemptStatus.Submitted, attempt.Status);
        Assert.Equal(new DateTime(2026, 12, 13, 10, 30, 0, DateTimeKind.Utc), attempt.SubmittedAtUtc);
    }

    [Fact]
    public async Task Submit_Twice_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _, _) = await SeedAsync(context);
        var attemptId = await StartAsync(context, testId);
        await SubmitAsync(context, Candidate, attemptId);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => SubmitAsync(context, Candidate, attemptId));
    }

    [Fact]
    public async Task Submit_AttemptClosedByNewStart_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _, otherTestId) = await SeedAsync(context);
        var oldAttempt = await StartAsync(context, testId);
        await StartAsync(context, otherTestId);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => SubmitAsync(context, Candidate, oldAttempt));
    }

    [Fact]
    public async Task Submit_OtherCandidatesAttempt_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var (testId, _, _, _) = await SeedAsync(context);
        var attemptId = await StartAsync(context, testId);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => SubmitAsync(context, OtherCandidate, attemptId));
    }

    [Fact]
    public async Task SaveAnswer_AfterSubmit_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, questionId, answerId, _) = await SeedAsync(context);
        var attemptId = await StartAsync(context, testId);
        await SubmitAsync(context, Candidate, attemptId);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            new SaveAttemptAnswerCommandHandler(context, Candidate, new FakeTimeProvider()).Handle(new SaveAttemptAnswerCommand
            {
                TestAttemptId = attemptId,
                QuestionId = questionId,
                AnswerIds = [answerId]
            }, CancellationToken.None));
    }
}
