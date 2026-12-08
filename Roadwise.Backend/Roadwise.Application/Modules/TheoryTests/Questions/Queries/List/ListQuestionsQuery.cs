namespace Roadwise.Application.Modules.TheoryTests.Questions.Queries.List;

/// <summary>
/// Questions of one test with their answers, for the owner (Admin) only.
/// Candidates never get this list, because it shows which answers are correct.
/// </summary>
public sealed class ListQuestionsQuery : BasePagedQuery<ListQuestionsQueryDto>
{
    /// <summary>Comes from the route (GET /TheoryTests/{testId}/Questions).</summary>
    [JsonIgnore]
    public int TheoryTestId { get; set; }

    /// <summary>Part of the question text (optional).</summary>
    public string? Search { get; init; }

    /// <summary>Only questions of this category (optional).</summary>
    public int? QuestionCategoryId { get; init; }
}
