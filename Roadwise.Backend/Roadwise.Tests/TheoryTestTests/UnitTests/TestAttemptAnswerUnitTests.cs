using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Saving the candidate's answers in an attempt (#41).</summary>
public class TestAttemptAnswerUnitTests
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

    /// <summary>Two published tests; the first has a question with three answers, the second has one question.</summary>
    private sealed record Seed(int TestId, int QuestionId, int[] AnswerIds, int OtherTestId, int OtherQuestionId, int OtherAnswerId);

    private static async Task<Seed> SeedAsync(DatabaseContext context)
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
            Answers =
            [
                new() { Text = "A", IsCorrect = true, OrderNumber = 1 },
                new() { Text = "B", IsCorrect = true, OrderNumber = 2 },
                new() { Text = "C", OrderNumber = 3 }
            ]
        };
        var otherQuestion = new QuestionEntity
        {
            TheoryTestId = otherTest.Id, QuestionCategoryId = category.Id, Text = "Drugo", Points = 3, OrderNumber = 1,
            Answers = [new() { Text = "X", IsCorrect = true, OrderNumber = 1 }, new() { Text = "Y", OrderNumber = 2 }]
        };
        context.Questions.AddRange(question, otherQuestion);
        await context.SaveChangesAsync(CancellationToken.None);

        return new Seed(
            test.Id, question.Id, question.Answers.OrderBy(a => a.OrderNumber).Select(a => a.Id).ToArray(),
            otherTest.Id, otherQuestion.Id, otherQuestion.Answers.First().Id);
    }

    private static Task<int> StartAsync(DatabaseContext context, IAppCurrentUser user, int testId) =>
        new StartTestAttemptCommandHandler(context, user, new FakeTimeProvider())
            .Handle(new StartTestAttemptCommand { TheoryTestId = testId }, CancellationToken.None);

    private static Task SaveAsync(DatabaseContext context, IAppCurrentUser user, int attemptId, int questionId, params int[] answerIds) =>
        new SaveAttemptAnswerCommandHandler(context, user, new FakeTimeProvider()).Handle(new SaveAttemptAnswerCommand
        {
            TestAttemptId = attemptId,
            QuestionId = questionId,
            AnswerIds = answerIds.ToList()
        }, CancellationToken.None);

    private static async Task<List<int>> SelectedAsync(DatabaseContext context, int attemptId, int questionId)
    {
        var dto = await new GetTestAttemptByIdQueryHandler(context, Candidate, new FakeTimeProvider())
            .Handle(new GetTestAttemptByIdQuery { Id = attemptId }, CancellationToken.None);
        return dto.Questions.Single(q => q.Id == questionId).SelectedAnswerIds.OrderBy(x => x).ToList();
    }

    [Fact]
    public async Task Save_MoreThanOneAnswer_IsReturnedByGetById()
    {
        using var context = GetInMemoryDbContext();
        var seed = await SeedAsync(context);
        var attemptId = await StartAsync(context, Candidate, seed.TestId);

        await SaveAsync(context, Candidate, attemptId, seed.QuestionId, seed.AnswerIds[0], seed.AnswerIds[1]);

        Assert.Equal(new[] { seed.AnswerIds[0], seed.AnswerIds[1] }, await SelectedAsync(context, attemptId, seed.QuestionId));
    }

    [Fact]
    public async Task Save_AgainReplacesSelection_AndEmptyListClearsIt()
    {
        using var context = GetInMemoryDbContext();
        var seed = await SeedAsync(context);
        var attemptId = await StartAsync(context, Candidate, seed.TestId);

        await SaveAsync(context, Candidate, attemptId, seed.QuestionId, seed.AnswerIds[0], seed.AnswerIds[1]);
        await SaveAsync(context, Candidate, attemptId, seed.QuestionId, seed.AnswerIds[1], seed.AnswerIds[2]);
        Assert.Equal(new[] { seed.AnswerIds[1], seed.AnswerIds[2] }, await SelectedAsync(context, attemptId, seed.QuestionId));

        await SaveAsync(context, Candidate, attemptId, seed.QuestionId);
        Assert.Empty(await SelectedAsync(context, attemptId, seed.QuestionId));
    }

    [Fact]
    public async Task Save_AnswerOfAnotherQuestion_ThrowsValidation()
    {
        using var context = GetInMemoryDbContext();
        var seed = await SeedAsync(context);
        var attemptId = await StartAsync(context, Candidate, seed.TestId);

        await Assert.ThrowsAsync<ValidationException>(() =>
            SaveAsync(context, Candidate, attemptId, seed.QuestionId, seed.AnswerIds[0], seed.OtherAnswerId));
        Assert.Empty(await SelectedAsync(context, attemptId, seed.QuestionId));
    }

    [Fact]
    public async Task Save_QuestionOfAnotherTest_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var seed = await SeedAsync(context);
        var attemptId = await StartAsync(context, Candidate, seed.TestId);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() =>
            SaveAsync(context, Candidate, attemptId, seed.OtherQuestionId, seed.OtherAnswerId));
    }

    [Fact]
    public async Task Save_OtherCandidatesAttempt_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var seed = await SeedAsync(context);
        var attemptId = await StartAsync(context, Candidate, seed.TestId);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() =>
            SaveAsync(context, OtherCandidate, attemptId, seed.QuestionId, seed.AnswerIds[0]));
    }

    [Fact]
    public async Task Save_AttemptClosedByNewStart_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var seed = await SeedAsync(context);
        var oldAttempt = await StartAsync(context, Candidate, seed.TestId);
        await StartAsync(context, Candidate, seed.OtherTestId); // e.g. in another tab

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            SaveAsync(context, Candidate, oldAttempt, seed.QuestionId, seed.AnswerIds[0]));
    }

    [Fact]
    public void Validator_RejectsDuplicateAnswerIds()
    {
        var result = new SaveAttemptAnswerCommandValidator()
            .Validate(new SaveAttemptAnswerCommand { TestAttemptId = 1, QuestionId = 1, AnswerIds = [5, 5] });

        Assert.False(result.IsValid);
    }
}
