namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.GetById;

public sealed class GetQuestionCategoryByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetQuestionCategoryByIdQuery, GetQuestionCategoryByIdQueryDto>
{
    public async Task<GetQuestionCategoryByIdQueryDto> Handle(GetQuestionCategoryByIdQuery request, CancellationToken ct)
    {
        var dto = await ctx.QuestionCategories
            .AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new GetQuestionCategoryByIdQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Points = x.Points,
                IsEnabled = x.IsEnabled
            })
            .FirstOrDefaultAsync(ct);

        return dto ?? throw new RoadwiseNotFoundException($"Kategorija (ID={request.Id}) nije pronađena.");
    }
}
