using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts;

/// <summary>
/// Handing in an attempt, in one place: the "Finish test" button (#42) and the time limit (#43) both end here,
/// so an attempt can never be submitted without being scored (#44).
/// </summary>
public static class TestAttemptSubmission
{
    /// <summary>Marks the attempt as submitted and scores it. The caller saves the changes.</summary>
    public static async Task SubmitAsync(IAppDbContext ctx, TestAttemptEntity attempt, DateTime submittedAtUtc, CancellationToken ct)
    {
        attempt.Status = TestAttemptStatus.Submitted;
        attempt.SubmittedAtUtc = submittedAtUtc;
        await ScoreAsync(ctx, attempt, ct);
    }

    /// <summary>
    /// All or nothing per question: full points only when the marked answers are exactly the correct ones
    /// (all correct marked, no wrong one), as in the official theory exam. Otherwise 0 for that question.
    /// The result is stored (total on the attempt, and one row per question for the result per category, #45),
    /// so later changes to the test do not change old results.
    /// </summary>
    private static async Task ScoreAsync(IAppDbContext ctx, TestAttemptEntity attempt, CancellationToken ct)
    {
        var questions = await ctx.Questions
            .Where(q => q.TheoryTestId == attempt.TheoryTestId)
            .Select(q => new
            {
                q.Id,
                q.Points,
                q.QuestionCategoryId,
                CategoryName = q.QuestionCategory!.Name,
                CorrectAnswerIds = q.Answers.Where(a => a.IsCorrect).Select(a => a.Id).ToList()
            })
            .ToListAsync(ct);

        // the candidate's marked answers, grouped per question
        var marked = (await ctx.TestAttemptAnswers
                .Where(x => x.TestAttemptId == attempt.Id)
                .Select(x => new { x.QuestionId, x.AnswerId })
                .ToListAsync(ct))
            .GroupBy(x => x.QuestionId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.AnswerId).ToHashSet());

        // one result row per question; the totals below are sums of these rows
        var results = questions
            .Select(q => new TestAttemptQuestionResultEntity
            {
                TestAttemptId = attempt.Id,
                QuestionId = q.Id,
                QuestionCategoryId = q.QuestionCategoryId,
                CategoryName = q.CategoryName,
                Points = q.Points,
                IsCorrect = marked.TryGetValue(q.Id, out var answers) && answers.SetEquals(q.CorrectAnswerIds)
            })
            .ToList();
        ctx.TestAttemptQuestionResults.AddRange(results);

        var score = results.Where(r => r.IsCorrect).Sum(r => r.Points);
        var maxScore = results.Sum(r => r.Points);

        var passPercentage = await ctx.TheoryTests
            .IgnoreQueryFilters() // the owner can delete a test while somebody is taking it
            .Where(t => t.Id == attempt.TheoryTestId)
            .Select(t => t.PassPercentage)
            .FirstAsync(ct);

        attempt.Score = score;
        attempt.MaxScore = maxScore;
        attempt.PassPercentage = passPercentage;
        // Whole numbers instead of a percentage with decimals: score / max >= pass / 100, multiplied out.
        // Exactly on the threshold passes (>=). A test with 0 points cannot be passed.
        attempt.Passed = maxScore > 0 && score * 100 >= passPercentage * maxScore;
    }
}
