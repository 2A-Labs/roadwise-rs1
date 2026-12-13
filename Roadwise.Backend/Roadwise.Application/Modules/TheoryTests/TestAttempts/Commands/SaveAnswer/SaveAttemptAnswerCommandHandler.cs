using FluentValidation.Results;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;

public sealed class SaveAttemptAnswerCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<SaveAttemptAnswerCommand, Unit>
{
    public async Task<Unit> Handle(SaveAttemptAnswerCommand request, CancellationToken ct)
    {
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu raditi testove.");

        // Only the candidate's own attempt; anything else is 404.
        var attempt = await ctx.TestAttempts
            .FirstOrDefaultAsync(x => x.Id == request.TestAttemptId && x.CandidateId == candidateId, ct);
        if (attempt is null)
            throw new RoadwiseNotFoundException($"Pokušaj (ID={request.TestAttemptId}) nije pronađen.");

        // Submitted (#42), or closed because the candidate started another test (e.g. an old tab).
        if (attempt.Status != TestAttemptStatus.InProgress)
            throw new RoadwiseConflictException("Ovaj pokušaj je završen ili zatvoren.");

        // Answers after the deadline are not accepted; the attempt is handed in with what it had (#43).
        if (await TestAttemptTimeLimit.SubmitIfOverAsync(ctx, attempt, timeProvider.GetUtcNow().UtcDateTime, ct))
        {
            await ctx.SaveChangesAsync(ct);
            throw new RoadwiseConflictException("Vrijeme za ovaj test je isteklo. Test je predan.");
        }

        // The question must belong to the test of this attempt.
        var questionInTest = await ctx.Questions
            .AnyAsync(x => x.Id == request.QuestionId && x.TheoryTestId == attempt.TheoryTestId, ct);
        if (!questionInTest)
            throw new RoadwiseNotFoundException($"Pitanje (ID={request.QuestionId}) nije u ovom testu.");

        // Every sent answer must be an answer of this question.
        var validAnswerIds = await ctx.Answers
            .Where(x => x.QuestionId == request.QuestionId && request.AnswerIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(ct);
        if (validAnswerIds.Count != request.AnswerIds.Count)
            throw new ValidationException([new ValidationFailure(nameof(request.AnswerIds), "Odgovor ne pripada ovom pitanju.")]);

        // Replace the selection: remove what was unmarked, add what is new, keep the rest.
        var saved = await ctx.TestAttemptAnswers
            .Where(x => x.TestAttemptId == attempt.Id && x.QuestionId == request.QuestionId)
            .ToListAsync(ct);

        ctx.TestAttemptAnswers.RemoveRange(saved.Where(x => !request.AnswerIds.Contains(x.AnswerId)));

        var savedIds = saved.Select(x => x.AnswerId).ToHashSet();
        foreach (var answerId in request.AnswerIds.Where(id => !savedIds.Contains(id)))
        {
            ctx.TestAttemptAnswers.Add(new TestAttemptAnswerEntity
            {
                TestAttemptId = attempt.Id,
                QuestionId = request.QuestionId,
                AnswerId = answerId
            });
        }

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
