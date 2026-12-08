using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// One question of a theory test. It belongs to exactly one test and one category,
/// and has its own answers (at least one of them is correct).
/// </summary>
public class QuestionEntity : BaseEntity
{
    public int TheoryTestId { get; set; }
    public TheoryTestEntity? TheoryTest { get; set; }

    public int QuestionCategoryId { get; set; }
    public QuestionCategoryEntity? QuestionCategory { get; set; }

    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Points a candidate gets for a fully correct answer. Copied from the category when the question is added,
    /// so changing the category later does not change questions that already exist.
    /// </summary>
    public int Points { get; set; }

    /// <summary>Position of the question inside its test (1, 2, 3...).</summary>
    public int OrderNumber { get; set; }

    /// <summary>
    /// Optional image (e.g. a traffic sign), as the relative URL returned by IFileStorage, e.g. /uploads/questions/x.jpg.
    /// </summary>
    public string? ImagePath { get; set; }

    public ICollection<AnswerEntity> Answers { get; set; } = new List<AnswerEntity>();

    public static class Constraints
    {
        public const int TextMaxLength = 1000;
        public const int AnswersMin = 2;
        public const int AnswersMax = 4;
        public const int ImagePathMaxLength = 300;
        public const long ImageMaxBytes = 2 * 1024 * 1024; // 2 MB
    }
}
