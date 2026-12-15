using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;

public sealed class GetTestAttemptByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<GetTestAttemptByIdQuery, GetTestAttemptByIdQueryDto>
{
    public async Task<GetTestAttemptByIdQueryDto> Handle(GetTestAttemptByIdQuery request, CancellationToken ct)
    {
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu raditi testove.");

        // Only the candidate's own attempt; anything else is 404.
        // Tracked (no AsNoTracking): it may be closed below if its time is over.
        var attempt = await ctx.TestAttempts
            .IgnoreQueryFilters() // the test may be deleted in the meantime, its attempts are kept
            .Include(x => x.TheoryTest)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.CandidateId == candidateId && !x.IsDeleted, ct);
        if (attempt is null)
            throw new RoadwiseNotFoundException($"Pokušaj (ID={request.Id}) nije pronađen.");

        // A finished attempt is shown by the result and review pages (#45, #47), not here.
        if (attempt.Status != TestAttemptStatus.InProgress)
            throw new RoadwiseConflictException("Ovaj pokušaj je već završen.");

        // e.g. the candidate closed the tab and came back after the deadline (#43).
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (await TestAttemptTimeLimit.SubmitIfOverAsync(ctx, attempt, now, ct))
        {
            await ctx.SaveChangesAsync(ct);
            throw new RoadwiseConflictException("Vrijeme za ovaj test je isteklo. Test je predan.");
        }

        // Questions in the order the owner set (OrderNumber), answers too. IsCorrect is never selected.
        var questions = await ctx.Questions
            .AsNoTracking()
            .Where(q => q.TheoryTestId == attempt.TheoryTestId)
            .OrderBy(q => q.OrderNumber)
            .Select(q => new AttemptQuestionDto
            {
                Id = q.Id,
                Text = q.Text,
                ImagePath = q.ImagePath,
                QuestionCategoryName = q.QuestionCategory!.Name,
                Points = q.Points,
                Answers = q.Answers
                    .OrderBy(a => a.OrderNumber)
                    .Select(a => new AttemptAnswerDto { Id = a.Id, Text = a.Text })
                    .ToList(),
                SelectedAnswerIds = ctx.TestAttemptAnswers
                    .Where(s => s.TestAttemptId == attempt.Id && s.QuestionId == q.Id)
                    .Select(s => s.AnswerId)
                    .ToList()
            })
            .ToListAsync(ct);

        return new GetTestAttemptByIdQueryDto
        {
            Id = attempt.Id,
            TheoryTestTitle = attempt.TheoryTest!.Title,
            SecondsLeft = TestAttemptTimeLimit.SecondsLeft(attempt, now),
            Questions = questions
        };
    }
}
