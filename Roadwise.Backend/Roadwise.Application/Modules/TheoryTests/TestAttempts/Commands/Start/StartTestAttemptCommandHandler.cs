using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;

public sealed class StartTestAttemptCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<StartTestAttemptCommand, int>
{
    public async Task<int> Handle(StartTestAttemptCommand request, CancellationToken ct)
    {
        // Only candidates take tests; the owner prepares them.
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu raditi testove.");

        // A draft or unpublished test gives 404, the same as in the candidate's list and GetById.
        var testIsPublished = await ctx.TheoryTests
            .AnyAsync(x => x.Id == request.TheoryTestId && x.Status == TheoryTestStatus.Published, ct);
        if (!testIsPublished)
            throw new RoadwiseNotFoundException($"Test (ID={request.TheoryTestId}) nije pronađen.");

        // A new test closes every unfinished attempt of this candidate (of any test).
        // They stay in the database as Abandoned, they are not deleted.
        var unfinished = await ctx.TestAttempts
            .Where(x => x.CandidateId == candidateId && x.Status == TestAttemptStatus.InProgress)
            .ToListAsync(ct);
        foreach (var old in unfinished)
            old.Status = TestAttemptStatus.Abandoned;

        var attempt = new TestAttemptEntity
        {
            CandidateId = candidateId,
            TheoryTestId = request.TheoryTestId,
            Status = TestAttemptStatus.InProgress,
            StartedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };
        ctx.TestAttempts.Add(attempt);

        // One SaveChanges = one transaction: the old attempts are closed and the new one is created together.
        // If two Start requests come at the same moment, the unique index lets only one of them through (409).
        await ctx.SaveChangesAsync(ct);

        return attempt.Id;
    }
}
