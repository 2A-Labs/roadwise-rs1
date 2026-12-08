namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.List;

public sealed class ListQuestionCategoriesQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListQuestionCategoriesQuery, PageResult<ListQuestionCategoriesQueryDto>>
{
    public async Task<PageResult<ListQuestionCategoriesQueryDto>> Handle(ListQuestionCategoriesQuery request, CancellationToken ct)
    {
        var q = ctx.QuestionCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Name.ToLower().Contains(search));
        }

        if (request.IsEnabled is not null)
            q = q.Where(x => x.IsEnabled == request.IsEnabled);

        // ThenBy(Id) makes the order stable for paging.
        var projectedQuery = q.OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new ListQuestionCategoriesQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Points = x.Points,
                IsEnabled = x.IsEnabled
            });

        return await PageResult<ListQuestionCategoriesQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
