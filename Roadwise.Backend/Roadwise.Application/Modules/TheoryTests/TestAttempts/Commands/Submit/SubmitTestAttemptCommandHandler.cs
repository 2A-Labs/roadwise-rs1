using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;

public sealed class SubmitTestAttemptCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<SubmitTestAttemptCommand, Unit>
{
    public async Task<Unit> Handle(SubmitTestAttemptCommand request, CancellationToken ct)
    {
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu raditi testove.");

        // Only the candidate's own attempt; anything else is 404.
        var attempt = await ctx.TestAttempts
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.CandidateId == candidateId, ct);
        if (attempt is null)
            throw new RoadwiseNotFoundException($"Pokušaj (ID={request.Id}) nije pronađen.");

        // Already submitted (e.g. a double click), or closed because another test was started.
        if (attempt.Status != TestAttemptStatus.InProgress)
            throw new RoadwiseConflictException("Ovaj pokušaj je već završen.");

        attempt.Status = TestAttemptStatus.Submitted;
        // TimeProvider instead of DateTime.UtcNow, so unit tests can control the time.
        attempt.SubmittedAtUtc = timeProvider.GetUtcNow().UtcDateTime;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
