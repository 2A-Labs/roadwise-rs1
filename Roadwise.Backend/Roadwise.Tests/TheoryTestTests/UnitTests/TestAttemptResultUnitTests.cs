using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Update;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetResult;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.List;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Delete;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>The result of a submitted attempt (#45): total, pass status and result per category.</summary>
public class TestAttemptResultUnitTests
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
    private static readonly DateTimeOffset StartTime = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

    /// <summary>The clock matters only for tests that edit a question after the attempt (created/deleted times).</summary>
    private static DatabaseContext GetInMemoryDbContext(TimeProvider? clock = null)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, clock ?? new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>
    /// Published test, pass 50 %, 30 min: "Znakovi" has two questions (3 points each), "Raskrsnice" one (4 points).
    /// Each question has a correct answer and a wrong one. Returns ids: test, then (question, correct, wrong) x3.
    /// </summary>
    private sealed record Seed(int TestId, int SignsCategoryId, (int Q, int Ok, int Wrong)[] Questions);

    private static async Task<Seed> SeedAsync(DatabaseContext context)
    {
        var signs = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true };
        var crossings = new QuestionCategoryEntity { Name = "Raskrsnice", Points = 4, IsEnabled = true };
        var test = new TheoryTestEntity { Title = "Probni", PassPercentage = 50, Status = TheoryTestStatus.Published, TimeLimitMinutes = 30 };
        context.QuestionCategories.AddRange(signs, crossings);
        context.TheoryTests.Add(test);
        await context.SaveChangesAsync(CancellationToken.None);

        QuestionEntity Question(QuestionCategoryEntity category, int order) => new()
        {
            TheoryTestId = test.Id, QuestionCategoryId = category.Id, Text = $"Pitanje {order}", Points = category.Points, OrderNumber = order,
            Answers = [new() { Text = "Tačno", IsCorrect = true, OrderNumber = 1 }, new() { Text = "Netačno", OrderNumber = 2 }]
        };
        var questions = new[] { Question(signs, 1), Question(signs, 2), Question(crossings, 3) };
        context.Questions.AddRange(questions);
        await context.SaveChangesAsync(CancellationToken.None);

        return new Seed(test.Id, signs.Id, questions
            .Select(q => (q.Id, q.Answers.Single(a => a.IsCorrect).Id, q.Answers.Single(a => !a.IsCorrect).Id))
            .ToArray());
    }

    private static Task<int> StartAsync(DatabaseContext context, TimeProvider time, int testId) =>
        new StartTestAttemptCommandHandler(context, Candidate, time)
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    private static Task SaveAsync(DatabaseContext context, TimeProvider time, int attemptId, int questionId, int answerId) =>
        new SaveAttemptAnswerCommandHandler(context, Candidate, time).Handle(new SaveAttemptAnswerCommand
        {
            TestAttemptId = attemptId, QuestionId = questionId, AnswerIds = [answerId]
        }, CancellationToken.None);

    private static Task SubmitAsync(DatabaseContext context, TimeProvider time, int attemptId) =>
        new SubmitTestAttemptCommandHandler(context, Candidate, time)
            .Handle(new SubmitTestAttemptCommand { Id = attemptId }, CancellationToken.None);

    private static Task<GetTestAttemptResultQueryDto> ResultAsync(DatabaseContext context, IAppCurrentUser user, TimeProvider time, int attemptId) =>
        new GetTestAttemptResultQueryHandler(context, user, time)
            .Handle(new GetTestAttemptResultQuery { Id = attemptId }, CancellationToken.None);

    /// <summary>Q1 correct, Q2 wrong (both Znakovi), Q3 correct (Raskrsnice): 7 of 10 points.</summary>
    private static async Task<int> SubmittedAttemptAsync(DatabaseContext context, Seed s, FakeTimeProvider time)
    {
        var id = await StartAsync(context, time, s.TestId);
        await SaveAsync(context, time, id, s.Questions[0].Q, s.Questions[0].Ok);
        await SaveAsync(context, time, id, s.Questions[1].Q, s.Questions[1].Wrong);
        await SaveAsync(context, time, id, s.Questions[2].Q, s.Questions[2].Ok);
        time.Advance(TimeSpan.FromMinutes(12) + TimeSpan.FromSeconds(5));
        await SubmitAsync(context, time, id);
        return id;
    }

    [Fact]
    public async Task Result_HasTotalsAndResultPerCategory()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await SubmittedAttemptAsync(context, s, time);

        var r = await ResultAsync(context, Candidate, time, id);

        Assert.Equal(7, r.Score);
        Assert.Equal(10, r.MaxScore);
        Assert.Equal(70, r.Percentage);
        Assert.Equal(50, r.PassPercentage);
        Assert.True(r.Passed);
        Assert.Equal(2, r.CorrectCount);
        Assert.Equal(3, r.QuestionCount);
        Assert.Equal(12 * 60 + 5, r.TimeUsedSeconds);
        Assert.Equal(30, r.TimeLimitMinutes);

        // alphabetical: Raskrsnice, Znakovi
        Assert.Equal(new[] { "Raskrsnice", "Znakovi" }, r.Categories.Select(c => c.Name));
        var signs = r.Categories[1];
        Assert.Equal((3, 6, 1, 2), (signs.Score, signs.MaxScore, signs.CorrectCount, signs.QuestionCount));
    }

    [Fact]
    public async Task Result_RenamingCategoryLater_DoesNotChangeOldResult()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await SubmittedAttemptAsync(context, s, time);

        (await context.QuestionCategories.SingleAsync(x => x.Id == s.SignsCategoryId)).Name = "Saobraćajni znakovi";
        await context.SaveChangesAsync(CancellationToken.None);

        var r = await ResultAsync(context, Candidate, time, id);
        Assert.Contains(r.Categories, c => c.Name == "Znakovi");
    }


    [Fact]
    public async Task Result_OfOtherCandidate_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await SubmittedAttemptAsync(context, s, time);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => ResultAsync(context, OtherCandidate, time, id));
    }

    [Fact]
    public async Task Result_OfUnfinishedOrAbandonedAttempt_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var first = await StartAsync(context, time, s.TestId);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => ResultAsync(context, Candidate, time, first)); // still running

        await StartAsync(context, time, s.TestId); // closes "first" as Abandoned
        await Assert.ThrowsAsync<RoadwiseConflictException>(() => ResultAsync(context, Candidate, time, first));
    }

    [Fact]
    public async Task Result_AfterDeadline_SubmitsAndShowsResult()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await StartAsync(context, time, s.TestId);
        await SaveAsync(context, time, id, s.Questions[2].Q, s.Questions[2].Ok);

        time.Advance(TimeSpan.FromHours(2)); // came back long after the 30 minutes
        var r = await ResultAsync(context, Candidate, time, id);

        Assert.Equal(4, r.Score);
        Assert.Equal(30 * 60, r.TimeUsedSeconds); // submitted at the deadline
    }

    [Fact]
    public async Task Submit_SavesOneResultRowPerQuestion()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await SubmittedAttemptAsync(context, s, time);

        var rows = await context.TestAttemptQuestionResults.Where(x => x.TestAttemptId == id).ToListAsync();
        Assert.Equal(3, rows.Count);
        Assert.Equal(2, rows.Count(x => x.IsCorrect));
    }

    [Fact]
    public async Task Result_OfAttemptSubmittedBeforeScoringExisted_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        // an old row: submitted, but without score and pass threshold
        var old = new TestAttemptEntity
        {
            CandidateId = 10, TheoryTestId = s.TestId, Status = TestAttemptStatus.Submitted,
            StartedAtUtc = StartTime.UtcDateTime, SubmittedAtUtc = StartTime.UtcDateTime.AddMinutes(5)
        };
        context.TestAttempts.Add(old);
        await context.SaveChangesAsync(CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            ResultAsync(context, Candidate, new FakeTimeProvider(StartTime), old.Id));
    }

    [Fact]
    public async Task Mistakes_OnlyWrongQuestions_WithMarkedAndCorrectAnswers()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await SubmittedAttemptAsync(context, s, time); // only Q2 is wrong

        var mistake = Assert.Single((await ResultAsync(context, Candidate, time, id)).Mistakes);

        Assert.Equal((s.Questions[1].Q, 2, "Pitanje 2"), (mistake.QuestionId, mistake.OrderNumber, mistake.Text));
        Assert.Equal(new[] { "Netačno" }, mistake.MarkedAnswers);
        Assert.Equal(new[] { "Tačno" }, mistake.CorrectAnswers);
    }

    [Fact]
    public async Task Mistakes_UnansweredQuestions_HaveNoMarkedAnswers_AndKeepTestOrder()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await StartAsync(context, time, s.TestId);
        await SubmitAsync(context, time, id);

        var mistakes = (await ResultAsync(context, Candidate, time, id)).Mistakes;

        Assert.Equal(new[] { 1, 2, 3 }, mistakes.Select(m => m.OrderNumber));
        Assert.All(mistakes, m => Assert.Empty(m.MarkedAnswers));
    }

    [Fact]
    public async Task Mistakes_QuestionEditedLater_StillShowAnswersFromTheAttempt()
    {
        var time = new FakeTimeProvider(StartTime);
        using var context = GetInMemoryDbContext(time);
        var s = await SeedAsync(context);
        var id = await SubmittedAttemptAsync(context, s, time);

        time.Advance(TimeSpan.FromDays(1));
        context.ChangeTracker.Clear(); // the owner's request has its own context
        (await context.TheoryTests.SingleAsync()).Status = TheoryTestStatus.Unpublished;
        await context.SaveChangesAsync(CancellationToken.None);
        await new UpdateQuestionCommandHandler(context).Handle(new UpdateQuestionCommand
        {
            TheoryTestId = s.TestId, Id = s.Questions[1].Q, QuestionCategoryId = s.SignsCategoryId, Text = "Pitanje 2",
            Answers = [new() { Text = "Novi tačan", IsCorrect = true }, new() { Text = "Novi netačan" }]
        }, CancellationToken.None);
        context.ChangeTracker.Clear();

        var mistake = Assert.Single((await ResultAsync(context, Candidate, time, id)).Mistakes);
        Assert.Equal(new[] { "Netačno" }, mistake.MarkedAnswers);
        Assert.Equal(new[] { "Tačno" }, mistake.CorrectAnswers); // not "Novi tačan"
    }

    [Fact]
    public async Task Mistakes_QuestionDeletedLater_IsStillShown()
    {
        var time = new FakeTimeProvider(StartTime);
        using var context = GetInMemoryDbContext(time);
        var s = await SeedAsync(context);
        var id = await SubmittedAttemptAsync(context, s, time);

        time.Advance(TimeSpan.FromDays(1));
        context.ChangeTracker.Clear(); // the owner's request has its own context
        (await context.TheoryTests.SingleAsync()).Status = TheoryTestStatus.Unpublished;
        await context.SaveChangesAsync(CancellationToken.None);
        await new DeleteQuestionCommandHandler(context).Handle(
            new DeleteQuestionCommand { TheoryTestId = s.TestId, Id = s.Questions[1].Q }, CancellationToken.None);
        context.ChangeTracker.Clear();

        var mistake = Assert.Single((await ResultAsync(context, Candidate, time, id)).Mistakes);
        Assert.Equal("Pitanje 2", mistake.Text);
        Assert.Equal(new[] { "Tačno" }, mistake.CorrectAnswers);
    }

    private static async Task DeleteTestAsync(DatabaseContext context, int testId)
    {
        context.ChangeTracker.Clear(); // every request has its own context
        await new DeleteTheoryTestCommandHandler(context).Handle(new DeleteTheoryTestCommand { Id = testId }, CancellationToken.None);
        context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task TestDeletedLater_ResultAndHistoryAreKept()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await SubmittedAttemptAsync(context, s, time);

        await DeleteTestAsync(context, s.TestId);

        var result = await ResultAsync(context, Candidate, time, id);
        Assert.Equal(("Probni", 7), (result.TheoryTestTitle, result.Score));
        Assert.Single(result.Mistakes);

        var history = await new ListMyTestAttemptsQueryHandler(context, Candidate, time)
            .Handle(new ListMyTestAttemptsQuery(), CancellationToken.None);
        Assert.Equal(id, Assert.Single(history.Items).Id);
    }

    [Fact]
    public async Task TestDeletedDuringAttempt_CandidateCanStillFinish()
    {
        using var context = GetInMemoryDbContext();
        var s = await SeedAsync(context);
        var time = new FakeTimeProvider(StartTime);
        var id = await StartAsync(context, time, s.TestId);
        await SaveAsync(context, time, id, s.Questions[2].Q, s.Questions[2].Ok);

        await DeleteTestAsync(context, s.TestId);

        var attempt = await new GetTestAttemptByIdQueryHandler(context, Candidate, time)
            .Handle(new GetTestAttemptByIdQuery { Id = id }, CancellationToken.None);
        Assert.Equal(3, attempt.Questions.Count);
        await SubmitAsync(context, time, id);
        Assert.Equal(4, (await ResultAsync(context, Candidate, time, id)).Score);
    }
}
