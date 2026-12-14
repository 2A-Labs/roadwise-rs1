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
            .Include(x => x.TheoryTest)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.CandidateId == candidateId, ct);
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
            Categories = categories
        };
    }
}
