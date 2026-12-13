using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Scoring a submitted attempt (#44): all or nothing per question, pass when score % >= threshold.</summary>
public class TestAttemptScoringUnitTests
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

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>
    /// A published test (pass 60 %, total 10 points):
    /// Q1 = 4 points, two correct answers (A, B) and a wrong one (C);
    /// Q2 = 6 points, one correct answer (X) and a wrong one (Y).
    /// </summary>
    private sealed record Seed(int TestId, int Q1, int A, int B, int C, int Q2, int X, int Y);

    private static async Task<Seed> SeedAsync(DatabaseContext context, int? timeLimitMinutes = null)
    {
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 4, IsEnabled = true };
        var test = new TheoryTestEntity
        {
            Title = "Test", PassPercentage = 60, Status = TheoryTestStatus.Published, TimeLimitMinutes = timeLimitMinutes
        };
        context.QuestionCategories.Add(category);
        context.TheoryTests.Add(test);
        await context.SaveChangesAsync(CancellationToken.None);

        var q1 = new QuestionEntity
        {
            TheoryTestId = test.Id, QuestionCategoryId = category.Id, Text = "Dva tačna", Points = 4, OrderNumber = 1,
            Answers =
            [
                new() { Text = "A", IsCorrect = true, OrderNumber = 1 },
                new() { Text = "B", IsCorrect = true, OrderNumber = 2 },
                new() { Text = "C", OrderNumber = 3 }
            ]
        };
        var q2 = new QuestionEntity
        {
            TheoryTestId = test.Id, QuestionCategoryId = category.Id, Text = "Jedan tačan", Points = 6, OrderNumber = 2,
            Answers = [new() { Text = "X", IsCorrect = true, OrderNumber = 1 }, new() { Text = "Y", OrderNumber = 2 }]
        };
        context.Questions.AddRange(q1, q2);
        await context.SaveChangesAsync(CancellationToken.None);

        int Id(QuestionEntity q, string text) => q.Answers.Single(a => a.Text == text).Id;
        return new Seed(test.Id, q1.Id, Id(q1, "A"), Id(q1, "B"), Id(q1, "C"), q2.Id, Id(q2, "X"), Id(q2, "Y"));
    }

    private static Task<int> StartAsync(DatabaseContext context, int testId, TimeProvider? time = null) =>
        new StartTestAttemptCommandHandler(context, Candidate, time ?? new FakeTimeProvider())
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    private static Task SaveAsync(DatabaseContext context, int attemptId, int questionId, params int[] answerIds) =>
        new SaveAttemptAnswerCommandHandler(context, Candidate, new FakeTimeProvider()).Handle(new SaveAttemptAnswerCommand
        {
            TestAttemptId = attemptId,
            QuestionId = questionId,
            AnswerIds = answerIds.ToList()
        }, CancellationToken.None);

    private static async Task<TestAttemptEntity> SubmitAsync(DatabaseContext context, int attemptId)
    {
        await new SubmitTestAttemptCommandHandler(context, Candidate, new FakeTimeProvider())
            .Handle(new SubmitTestAttemptCommand { Id = attemptId }, CancellationToken.None);
        return await context.TestAttempts.SingleAsync(x => x.Id == attemptId);
    }

    [Fact]
    public async Task AllAnswersCorrect_FullPoints_Passed()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var id = await StartAsync(context, s.TestId);
        await SaveAsync(context, id, s.Q1, s.A, s.B);
        await SaveAsync(context, id, s.Q2, s.X);

        var attempt = await SubmitAsync(context, id);

        Assert.Equal(10, attempt.Score);
        Assert.Equal(10, attempt.MaxScore);
        Assert.True(attempt.Passed);
    }

    [Theory]
    [InlineData("A")]           // only one of the two correct answers
    [InlineData("A,B,C")]       // both correct, but also a wrong one
    [InlineData("C")]           // only the wrong one
    public async Task MultipleCorrectAnswers_AllOrNothing(string marked)
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var byText = new Dictionary<string, int> { ["A"] = s.A, ["B"] = s.B, ["C"] = s.C };
        var id = await StartAsync(context, s.TestId);
        await SaveAsync(context, id, s.Q1, marked.Split(',').Select(t => byText[t]).ToArray());
        await SaveAsync(context, id, s.Q2, s.X);

        var attempt = await SubmitAsync(context, id);

        Assert.Equal(6, attempt.Score); // only Q2
        Assert.True(attempt.Passed);    // 6 of 10 = 60 %, exactly on the threshold
    }

    [Fact]
    public async Task BelowThreshold_Failed_AndUnansweredQuestionsGiveZero()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var id = await StartAsync(context, s.TestId);
        await SaveAsync(context, id, s.Q1, s.A, s.B); // Q2 not answered

        var attempt = await SubmitAsync(context, id);

        Assert.Equal(4, attempt.Score);  // 40 % < 60 %
        Assert.Equal(10, attempt.MaxScore);
        Assert.False(attempt.Passed);
    }

    [Fact]
    public async Task NothingAnswered_ZeroAndFailed()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var id = await StartAsync(context, s.TestId);

        var attempt = await SubmitAsync(context, id);

        Assert.Equal(0, attempt.Score);
        Assert.False(attempt.Passed);
    }

    [Fact]
    public async Task NotSubmitted_HasNoScore()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var id = await StartAsync(context, s.TestId);
        await SaveAsync(context, id, s.Q2, s.X);

        var attempt = await context.TestAttempts.SingleAsync(x => x.Id == id);
        Assert.Null(attempt.Score);
        Assert.Null(attempt.MaxScore);
        Assert.Null(attempt.Passed);
    }

    [Fact]
    public async Task TimeRunsOut_AttemptIsScoredToo()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context, timeLimitMinutes: 30);
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));
        var id = await StartAsync(context, s.TestId, time);
        await new SaveAttemptAnswerCommandHandler(context, Candidate, time).Handle(new SaveAttemptAnswerCommand
        {
            TestAttemptId = id, QuestionId = s.Q2, AnswerIds = [s.X]
        }, CancellationToken.None);

        time.Advance(TimeSpan.FromHours(1)); // the candidate comes back too late
        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            new GetTestAttemptByIdQueryHandler(context, Candidate, time)
                .Handle(new GetTestAttemptByIdQuery { Id = id }, CancellationToken.None));

        var attempt = await context.TestAttempts.SingleAsync(x => x.Id == id);
        Assert.Equal(TestAttemptStatus.Submitted, attempt.Status);
        Assert.Equal(6, attempt.Score);
        Assert.True(attempt.Passed);
    }

    [Fact]
    public async Task AbandonedAttempt_HasNoScore()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var oldId = await StartAsync(context, s.TestId);
        await StartAsync(context, s.TestId); // closes the old one as Abandoned (no time limit)

        var old = await context.TestAttempts.SingleAsync(x => x.Id == oldId);
        Assert.Equal(TestAttemptStatus.Abandoned, old.Status);
        Assert.Null(old.Score);
    }
}
