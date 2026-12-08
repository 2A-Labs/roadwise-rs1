namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.List;

public sealed class ListQuestionCategoriesQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required int Points { get; init; }
    public required bool IsEnabled { get; init; }
}
