namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Create;

/// <summary>
/// Uploads a new video lesson (#48). Only the owner (Admin).
/// The controller turns the uploaded IFormFile into a stream, so this layer does not depend on ASP.NET.
/// </summary>
public sealed class CreateVideoLessonCommand : IRequest<int>
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int QuestionCategoryId { get; set; }

    /// <summary>Length of the video in seconds, read from the file by the browser.</summary>
    public int DurationSeconds { get; set; }

    /// <summary>Content of the uploaded file.</summary>
    public Stream Content { get; set; } = Stream.Null;

    /// <summary>Size in bytes, measured by the server while receiving the file.</summary>
    public long Length { get; set; }
}
