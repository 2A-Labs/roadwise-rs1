namespace Roadwise.Application.Modules.TheoryTests.LearningDocuments.Queries.List;

public sealed class ListLearningDocumentsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListLearningDocumentsQuery, PageResult<ListLearningDocumentsQueryDto>>
{
    public async Task<PageResult<ListLearningDocumentsQueryDto>> Handle(ListLearningDocumentsQuery request, CancellationToken ct)
    {
        var q = ctx.LearningDocuments.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(x => x.Title.ToLower().Contains(search));
        }

        if (request.QuestionCategoryId is int categoryId)
            q = q.Where(x => x.QuestionCategoryId == categoryId);

        // Newest first; ThenBy(Id) keeps paging stable.
        var projected = q
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new ListLearningDocumentsQueryDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                QuestionCategoryId = x.QuestionCategoryId,
                QuestionCategoryName = x.QuestionCategory!.Name,
                FileUrl = x.FilePath,
                SizeBytes = x.SizeBytes,
                CreatedAtUtc = x.CreatedAtUtc
            });

        return await PageResult<ListLearningDocumentsQueryDto>.FromQueryableAsync(projected, request.Paging, ct);
    }
}
