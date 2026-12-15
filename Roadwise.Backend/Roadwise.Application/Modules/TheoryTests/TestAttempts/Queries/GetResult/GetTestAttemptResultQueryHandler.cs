using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetResult;

public sealed class GetTestAttemptResultQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<GetTestAttemptResultQuery, GetTestAttemptResultQueryDto>
{
    public async Task<GetTestAttemptResultQueryDto> Handle(GetTestAttemptResultQuery request, CancellationToken ct)
    {
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu pregledati svoje rezultate.");

        // Only the candidate's own attempt: someone else's result is 404, the same as one that does not exist.
        var attempt = await ctx.TestAttempts
            .IgnoreQueryFilters() // the test may be deleted in the meantime, its attempts are kept
            .Include(x => x.TheoryTest)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.CandidateId == candidateId && !x.IsDeleted, ct);
        if (attempt is null)
            throw new RoadwiseNotFoundException($"Pokušaj (ID={request.Id}) nije pronađen.");

        // The time ran out while the candidate was away: hand it in now, then show the result (#43).
        if (await TestAttemptTimeLimit.SubmitIfOverAsync(ctx, attempt, timeProvider.GetUtcNow().UtcDateTime, ct))
            await ctx.SaveChangesAsync(ct);

        // Still running, or abandoned (closed by starting another test): there is no result.
        if (attempt.Status != TestAttemptStatus.Submitted)
            throw new RoadwiseConflictException("Ovaj pokušaj nema rezultat jer nije predan.");

        // Submitted before scoring existed (#44, #45), so nothing was saved for it.
        if (attempt.Score is null || attempt.MaxScore is null || attempt.Passed is null || attempt.PassPercentage is null)
            throw new RoadwiseConflictException("Za ovaj pokušaj rezultat nije sačuvan.");

        var results = await ctx.TestAttemptQuestionResults
            .AsNoTracking()
            .Where(x => x.TestAttemptId == attempt.Id)
            .ToListAsync(ct);

        var categories = results
            .GroupBy(x => x.CategoryName)
            .OrderBy(g => g.Key)
            .Select(g => new CategoryResultDto
            {
                Name = g.Key,
                Score = g.Where(x => x.IsCorrect).Sum(x => x.Points),
                MaxScore = g.Sum(x => x.Points),
                CorrectCount = g.Count(x => x.IsCorrect),
                QuestionCount = g.Count()
            })
            .ToList();

        var score = attempt.Score!.Value;
        var maxScore = attempt.MaxScore!.Value;

        return new GetTestAttemptResultQueryDto
        {
            Id = attempt.Id,
            TheoryTestId = attempt.TheoryTestId,
            TheoryTestTitle = attempt.TheoryTest!.Title,
            SubmittedAtUtc = attempt.SubmittedAtUtc!.Value,
            TimeUsedSeconds = (int)(attempt.SubmittedAtUtc!.Value - attempt.StartedAtUtc).TotalSeconds,
            TimeLimitMinutes = attempt.TimeLimitMinutes,
            Score = score,
            MaxScore = maxScore,
            // integer division rounds down, so 79.9 % is never shown as 80 % on a failed test
            Percentage = maxScore == 0 ? 0 : score * 100 / maxScore,
            PassPercentage = attempt.PassPercentage!.Value,
            Passed = attempt.Passed!.Value,
            CorrectCount = results.Count(x => x.IsCorrect),
            QuestionCount = results.Count,
            Categories = categories,
            Mistakes = await GetMistakesAsync(attempt.Id, results, ct)
        };
    }

    /// <summary>
    /// The wrong and unanswered questions (#47). Only called for the candidate's own submitted attempt,
    /// so the correct answers are never sent while the test is still running.
    /// </summary>
    private async Task<List<MistakeDto>> GetMistakesAsync(int attemptId, List<TestAttemptQuestionResultEntity> results, CancellationToken ct)
    {
        // question id -> when it was scored
        var scoredAt = results.Where(x => !x.IsCorrect).ToDictionary(x => x.QuestionId, x => x.CreatedAtUtc);
        var questionIds = scoredAt.Keys.ToList();

        var markedIds = (await ctx.TestAttemptAnswers
                .Where(x => x.TestAttemptId == attemptId)
                .Select(x => x.AnswerId)
                .ToListAsync(ct))
            .ToHashSet();

        // Editing a question soft deletes its answers and adds new ones, so deleted rows are read too:
        // otherwise the candidate's answers would disappear from old attempts after an edit.
        var questions = await ctx.Questions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.Answers)
            .Where(x => questionIds.Contains(x.Id))
            .OrderBy(x => x.OrderNumber)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

        return questions
            .Select(q => new MistakeDto
            {
                QuestionId = q.Id,
                OrderNumber = q.OrderNumber,
                Text = q.Text,
                ImagePath = q.ImagePath,
                MarkedAnswers = Texts(q.Answers.Where(a => markedIds.Contains(a.Id))),
                CorrectAnswers = Texts(q.Answers.Where(a => a.IsCorrect && ExistedAt(a, scoredAt[q.Id])))
            })
            .ToList();
    }

    private static List<string> Texts(IEnumerable<AnswerEntity> answers) =>
        answers.OrderBy(a => a.OrderNumber).Select(a => a.Text).ToList();

    /// <summary>The answer was part of the question at that moment (for a deleted answer, ModifiedAtUtc is when it was deleted).</summary>
    private static bool ExistedAt(AnswerEntity answer, DateTime time) =>
        answer.CreatedAtUtc <= time && (!answer.IsDeleted || answer.ModifiedAtUtc > time);
}
