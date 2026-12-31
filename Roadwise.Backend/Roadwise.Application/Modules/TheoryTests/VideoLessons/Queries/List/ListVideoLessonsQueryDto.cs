namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Queries.List;

public sealed class ListVideoLessonsQueryDto
{
    public required int Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required int QuestionCategoryId { get; init; }
    public required string QuestionCategoryName { get; init; }

    /// <summary>Relative URL of the video file.</summary>
    public required string VideoUrl { get; init; }
    public required int DurationSeconds { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}
