namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.List;

public sealed class ListQuestionCategoriesQuery : BasePagedQuery<ListQuestionCategoriesQueryDto>
{
    /// <summary>Part of the name (optional).</summary>
    public string? Search { get; init; }

    /// <summary>true = only enabled, false = only disabled, null = all (optional).</summary>
    public bool? IsEnabled { get; init; }
}
