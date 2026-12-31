using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// A video lesson the owner (Admin) uploads for candidates. It belongs to one question category,
/// so lessons and questions share the same areas (e.g. "Traffic signs").
/// The video itself is a file on disk (IFileStorage); the database only keeps its path.
/// </summary>
public class VideoLessonEntity : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int QuestionCategoryId { get; set; }
    public QuestionCategoryEntity? QuestionCategory { get; set; }

    /// <summary>Relative URL returned by IFileStorage, e.g. /uploads/videos/x.mp4.</summary>
    public string VideoPath { get; set; } = string.Empty;

    /// <summary>Length of the video, read from the file by the browser when it is chosen.</summary>
    public int DurationSeconds { get; set; }

    public static class Constraints
    {
        public const int TitleMaxLength = 100;
        public const int DescriptionMaxLength = 500;
        public const int VideoPathMaxLength = 300;
        public const long VideoMaxBytes = 200L * 1024 * 1024; // 200 MB
        public const int DurationSecondsMax = 4 * 60 * 60;    // 4 hours
    }
}
