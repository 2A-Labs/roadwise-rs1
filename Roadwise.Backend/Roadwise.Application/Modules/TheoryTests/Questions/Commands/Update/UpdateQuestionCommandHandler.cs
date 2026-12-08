using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Update;

public sealed class UpdateQuestionCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateQuestionCommand, Unit>
{
    public async Task<Unit> Handle(UpdateQuestionCommand request, CancellationToken ct)
    {
        // The question must belong to the test from the route, otherwise it is "not found".
        var question = await ctx.Questions
            .Include(x => x.TheoryTest)
            .Include(x => x.Answers)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TheoryTestId == request.TheoryTestId, ct);

        if (question is null)
            throw new RoadwiseNotFoundException($"Pitanje (ID={request.Id}) nije pronađeno u ovom testu.");

        // Same rule as editing the test (#33): candidates may be taking a published test right now.
        if (question.TheoryTest!.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Pitanja objavljenog testa se ne mogu mijenjati. Prvo ga povucite.");

        var category = await ctx.QuestionCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.QuestionCategoryId, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.QuestionCategoryId}) nije pronađena.");

        // Moving to a disabled category is not allowed, but keeping the current one is.
        if (!category.IsEnabled && category.Id != question.QuestionCategoryId)
            throw new RoadwiseConflictException("Kategorija je onemogućena i ne može se koristiti za pitanja.");

        question.QuestionCategoryId = category.Id;
        question.Text = request.Text.Trim();
        // Saving the question takes the current points of its category (copy, see QuestionEntity.Points).
        question.Points = category.Points;

        // Answers are replaced, not matched one by one: the old ones are soft deleted
        // (so later attempts that point to them keep their history) and the new ones are added.
        foreach (var oldAnswer in question.Answers.ToList())
            ctx.Answers.Remove(oldAnswer);

        foreach (var (answer, index) in request.Answers.Select((a, i) => (a, i)))
        {
            ctx.Answers.Add(new AnswerEntity
            {
                QuestionId = question.Id,
                Text = answer.Text.Trim(),
                IsCorrect = answer.IsCorrect,
                OrderNumber = index + 1
            });
        }

        // One SaveChanges: the question, removed and new answers are saved together or not at all.
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
