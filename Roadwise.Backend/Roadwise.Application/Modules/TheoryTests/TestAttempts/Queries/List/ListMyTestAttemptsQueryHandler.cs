using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.List;

public sealed class ListMyTestAttemptsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<ListMyTestAttemptsQuery, PageResult<ListMyTestAttemptsQueryDto>>
{
    public async Task<PageResult<ListMyTestAttemptsQueryDto>> Handle(ListMyTestAttemptsQuery request, CancellationToken ct)
    {
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu pregledati svoju historiju testova.");

        // An unfinished attempt whose time ran out while the candidate was away is handed in now,
        // so it shows up in the history with its result (#43). There is at most one unfinished attempt.
        var unfinished = await ctx.TestAttempts
            .FirstOrDefaultAsync(x => x.CandidateId == candidateId && x.Status == TestAttemptStatus.InProgress, ct);
        if (unfinished is not null
            && await TestAttemptTimeLimit.SubmitIfOverAsync(ctx, unfinished, timeProvider.GetUtcNow().UtcDateTime, ct))
        {
            await ctx.SaveChangesAsync(ct);
        }

        // Only own, submitted attempts that have a result (the same check as the result page, so every row opens).
        // Abandoned ones are not part of the history.
        var q = ctx.TestAttempts
            .IgnoreQueryFilters() // attempts of a deleted test stay in the history
            .AsNoTracking()
            .Where(x => x.CandidateId == candidateId
                        && !x.IsDeleted
                        && x.Status == TestAttemptStatus.Submitted
                        && x.Score != null && x.MaxScore != null && x.Passed != null && x.PassPercentage != null);

        // Newest first; ThenBy(Id) keeps paging stable when two attempts have the same time.
        var projected = q
            .OrderByDescending(x => x.SubmittedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new ListMyTestAttemptsQueryDto
            {
                Id = x.Id,
                TheoryTestId = x.TheoryTestId,
                TheoryTestTitle = x.TheoryTest!.Title,
                SubmittedAtUtc = x.SubmittedAtUtc!.Value,
                Score = x.Score!.Value,
                MaxScore = x.MaxScore!.Value,
                Percentage = x.MaxScore == 0 ? 0 : x.Score!.Value * 100 / x.MaxScore!.Value,
                Passed = x.Passed!.Value
            });

        return await PageResult<ListMyTestAttemptsQueryDto>.FromQueryableAsync(projected, request.Paging, ct);
    }
}
