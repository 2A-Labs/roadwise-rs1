namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Queries.List;

public sealed class ListVideoLessonsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListVideoLessonsQuery, PageResult<ListVideoLessonsQueryDto>>
{
    public async Task<PageResult<ListVideoLessonsQueryDto>> Handle(ListVideoLessonsQuery request, CancellationToken ct)
    {
        var q = ctx.VideoLessons.AsNoTracking();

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
            .Select(x => new ListVideoLessonsQueryDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                QuestionCategoryId = x.QuestionCategoryId,
                QuestionCategoryName = x.QuestionCategory!.Name,
                VideoUrl = x.VideoPath,
                DurationSeconds = x.DurationSeconds,
                CreatedAtUtc = x.CreatedAtUtc
            });

        return await PageResult<ListVideoLessonsQueryDto>.FromQueryableAsync(projected, request.Paging, ct);
    }
}
