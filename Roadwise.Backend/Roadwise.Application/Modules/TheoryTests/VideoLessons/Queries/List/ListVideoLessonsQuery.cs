namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Queries.List;

/// <summary>Video lessons for the owner (#48), newest first, paged.</summary>
public sealed class ListVideoLessonsQuery : BasePagedQuery<ListVideoLessonsQueryDto>
{
    /// <summary>Part of the title (optional).</summary>
    public string? Search { get; init; }

    /// <summary>Only lessons of this category (optional).</summary>
    public int? QuestionCategoryId { get; init; }
}
