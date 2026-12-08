using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Delete;

public sealed class DeleteQuestionCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteQuestionCommand, Unit>
{
    public async Task<Unit> Handle(DeleteQuestionCommand request, CancellationToken ct)
    {
        var question = await ctx.Questions
            .Include(x => x.TheoryTest)
            .Include(x => x.Answers)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TheoryTestId == request.TheoryTestId, ct);

        if (question is null)
            throw new RoadwiseNotFoundException($"Pitanje (ID={request.Id}) nije pronađeno u ovom testu.");

        if (question.TheoryTest!.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Pitanja objavljenog testa se ne mogu brisati. Prvo ga povucite.");

        // Soft delete (see DatabaseContext.ApplyAuditAndSoftDelete): the answers go with the question.
        foreach (var answer in question.Answers.ToList())
            ctx.Answers.Remove(answer);
        ctx.Questions.Remove(question);

        // Close the gap, so the remaining questions stay numbered 1, 2, 3...
        var questionsAfter = await ctx.Questions
            .Where(x => x.TheoryTestId == request.TheoryTestId && x.OrderNumber > question.OrderNumber)
            .ToListAsync(ct);

        foreach (var q in questionsAfter)
            q.OrderNumber--;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
