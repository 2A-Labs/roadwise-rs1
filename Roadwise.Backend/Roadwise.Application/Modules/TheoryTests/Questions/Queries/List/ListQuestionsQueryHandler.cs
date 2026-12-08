namespace Roadwise.Application.Modules.TheoryTests.Questions.Queries.List;

public sealed class ListQuestionsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListQuestionsQuery, PageResult<ListQuestionsQueryDto>>
{
    public async Task<PageResult<ListQuestionsQueryDto>> Handle(ListQuestionsQuery request, CancellationToken ct)
    {
        // 404 for a missing test, instead of an empty list that looks like "no questions yet".
        if (!await ctx.TheoryTests.AnyAsync(x => x.Id == request.TheoryTestId, ct))
            throw new RoadwiseNotFoundException($"Test (ID={request.TheoryTestId}) nije pronađen.");

        var q = ctx.Questions
            .AsNoTracking()
            .Where(x => x.TheoryTestId == request.TheoryTestId);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Text.ToLower().Contains(search));
        }

        if (request.QuestionCategoryId is not null)
            q = q.Where(x => x.QuestionCategoryId == request.QuestionCategoryId);

        // ThenBy(Id) makes the order stable for paging.
        var projectedQuery = q.OrderBy(x => x.OrderNumber)
            .ThenBy(x => x.Id)
            .Select(x => new ListQuestionsQueryDto
            {
                Id = x.Id,
                OrderNumber = x.OrderNumber,
                Text = x.Text,
                Points = x.Points,
                QuestionCategoryId = x.QuestionCategoryId,
                // IgnoreQueryFilters is not needed: a category in use cannot be deleted (see DeleteQuestionCategoryCommandHandler).
                QuestionCategoryName = x.QuestionCategory!.Name,
                ImageUrl = x.ImagePath,
                Answers = x.Answers
                    .OrderBy(a => a.OrderNumber)
                    .Select(a => new ListQuestionsAnswerDto
                    {
                        Id = a.Id,
                        Text = a.Text,
                        IsCorrect = a.IsCorrect
                    })
                    .ToList()
            });

        return await PageResult<ListQuestionsQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
