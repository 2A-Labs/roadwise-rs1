namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.GetById;

public sealed class GetQuestionCategoryByIdQuery : IRequest<GetQuestionCategoryByIdQueryDto>
{
    public required int Id { get; init; }
}
