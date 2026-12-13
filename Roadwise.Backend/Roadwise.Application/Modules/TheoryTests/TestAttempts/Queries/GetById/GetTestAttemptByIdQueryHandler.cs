using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;

public sealed class GetTestAttemptByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetTestAttemptByIdQuery, GetTestAttemptByIdQueryDto>
{
    public async Task<GetTestAttemptByIdQueryDto> Handle(GetTestAttemptByIdQuery request, CancellationToken ct)
    {
        if (!currentUser.IsCandidate || currentUser.UserId is not int candidateId)
            throw new RoadwiseForbiddenException("Samo kandidati mogu raditi testove.");

        // Only the candidate's own attempt; anything else is 404.
        var attempt = await ctx.TestAttempts
            .AsNoTracking()
            .Where(x => x.Id == request.Id && x.CandidateId == candidateId)
            .Select(x => new { x.Id, x.TheoryTestId, TheoryTestTitle = x.TheoryTest!.Title, x.Status, x.StartedAtUtc })
            .FirstOrDefaultAsync(ct);
        if (attempt is null)
            throw new RoadwiseNotFoundException($"Pokušaj (ID={request.Id}) nije pronađen.");

        // A finished attempt is shown by the result and review pages (#45, #47), not here.
        if (attempt.Status != TestAttemptStatus.InProgress)
            throw new RoadwiseConflictException("Ovaj pokušaj je već završen.");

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
                OrderNumber = q.OrderNumber,
                Answers = q.Answers
                    .OrderBy(a => a.OrderNumber)
                    .Select(a => new AttemptAnswerDto { Id = a.Id, Text = a.Text, OrderNumber = a.OrderNumber })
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
            TheoryTestId = attempt.TheoryTestId,
            TheoryTestTitle = attempt.TheoryTestTitle,
            Status = attempt.Status,
            StartedAtUtc = attempt.StartedAtUtc,
            Questions = questions
        };
    }
}
