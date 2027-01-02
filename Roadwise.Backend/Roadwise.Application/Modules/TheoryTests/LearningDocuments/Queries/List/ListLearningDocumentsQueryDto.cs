namespace Roadwise.Application.Modules.TheoryTests.LearningDocuments.Queries.List;

public sealed class ListLearningDocumentsQueryDto
{
    public required int Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required int QuestionCategoryId { get; init; }
    public required string QuestionCategoryName { get; init; }

    /// <summary>Relative URL of the PDF file.</summary>
    public required string FileUrl { get; init; }
    public required long SizeBytes { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}
