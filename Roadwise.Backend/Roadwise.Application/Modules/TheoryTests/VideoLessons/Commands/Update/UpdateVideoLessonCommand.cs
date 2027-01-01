namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Update;

/// <summary>
/// Changes a video lesson (#49). Only the owner (Admin).
/// The video is replaced only when a new file is sent; otherwise the lesson keeps its current one.
/// </summary>
public sealed class UpdateVideoLessonCommand : IRequest<Unit>
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int QuestionCategoryId { get; set; }

    /// <summary>Content of the new video; empty when the video stays the same.</summary>
    public Stream Content { get; set; } = Stream.Null;

    /// <summary>Size of the new video in bytes; 0 = the video stays the same.</summary>
    public long Length { get; set; }

    /// <summary>Length of the new video in seconds; ignored when the video stays the same.</summary>
    public int DurationSeconds { get; set; }

    public bool HasNewVideo => Length > 0;
}
