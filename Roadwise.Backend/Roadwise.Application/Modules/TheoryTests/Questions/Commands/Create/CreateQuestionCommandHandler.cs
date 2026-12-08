using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;

public sealed class CreateQuestionCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateQuestionCommand, int>
{
    public async Task<int> Handle(CreateQuestionCommand request, CancellationToken ct)
    {
        var test = await ctx.TheoryTests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.TheoryTestId, ct);

        if (test is null)
            throw new RoadwiseNotFoundException($"Test (ID={request.TheoryTestId}) nije pronađen.");

        // Same rule as editing the test (#33): candidates may be taking a published test right now.
        if (test.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("U objavljen test se ne mogu dodavati pitanja. Prvo ga povucite.");

        var category = await ctx.QuestionCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.QuestionCategoryId, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.QuestionCategoryId}) nije pronađena.");

        if (!category.IsEnabled)
            throw new RoadwiseConflictException("Kategorija je onemogućena i ne može se koristiti za nova pitanja.");

        // The new question goes to the end of the test.
        var lastOrderNumber = await ctx.Questions
            .Where(x => x.TheoryTestId == request.TheoryTestId)
            .MaxAsync(x => (int?)x.OrderNumber, ct) ?? 0;

        var question = new QuestionEntity
        {
            TheoryTestId = request.TheoryTestId,
            QuestionCategoryId = request.QuestionCategoryId,
            Text = request.Text.Trim(),
            Points = category.Points, // copy, see QuestionEntity.Points
            OrderNumber = lastOrderNumber + 1,
            Answers = request.Answers
                .Select((a, index) => new AnswerEntity
                {
                    Text = a.Text.Trim(),
                    IsCorrect = a.IsCorrect,
                    OrderNumber = index + 1
                })
                .ToList()
        };

        // One SaveChanges saves the question and all its answers in one transaction.
        ctx.Questions.Add(question);
        await ctx.SaveChangesAsync(ct);

        return question.Id;
    }
}
