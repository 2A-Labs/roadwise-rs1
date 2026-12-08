namespace Roadwise.Application.Modules.TheoryTests.Questions.Queries.List;

public sealed class ListQuestionsQueryDto
{
    public required int Id { get; init; }
    public required int OrderNumber { get; init; }
    public required string Text { get; init; }
    public required int Points { get; init; }
    public required int QuestionCategoryId { get; init; }
    public required string QuestionCategoryName { get; init; }

    /// <summary>Relative URL of the image (e.g. /uploads/questions/x.jpg), or null.</summary>
    public string? ImageUrl { get; init; }
    public required List<ListQuestionsAnswerDto> Answers { get; init; }
}

public sealed class ListQuestionsAnswerDto
{
    public required int Id { get; init; }
    public required string Text { get; init; }
    public required bool IsCorrect { get; init; }
}
