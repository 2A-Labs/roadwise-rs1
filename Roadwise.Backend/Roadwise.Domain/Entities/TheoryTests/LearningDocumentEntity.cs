using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// A PDF document the owner (Admin) uploads for candidates. Like video lessons, it belongs to one question category,
/// the file is on disk (IFileStorage) and the database only keeps its path.
/// </summary>
public class LearningDocumentEntity : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int QuestionCategoryId { get; set; }
    public QuestionCategoryEntity? QuestionCategory { get; set; }

    /// <summary>Relative URL returned by IFileStorage, e.g. /uploads/documents/x.pdf.</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>File size measured by the server; saved, so the list does not have to read every file from disk.</summary>
    public long SizeBytes { get; set; }

    public static class Constraints
    {
        public const int TitleMaxLength = 100;
        public const int DescriptionMaxLength = 500;
        public const int FilePathMaxLength = 300;
        public const long FileMaxBytes = 20 * 1024 * 1024; // 20 MB
    }
}
