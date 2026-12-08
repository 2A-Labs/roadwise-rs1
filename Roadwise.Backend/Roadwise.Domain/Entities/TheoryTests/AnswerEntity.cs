using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// One offered answer to a question. A question may have more than one correct answer,
/// as in the official driving theory test.
/// </summary>
public class AnswerEntity : BaseEntity
{
    public int QuestionId { get; set; }
    public QuestionEntity? Question { get; set; }

    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }

    /// <summary>Position of the answer inside its question (1, 2, 3...).</summary>
    public int OrderNumber { get; set; }

    public static class Constraints
    {
        public const int TextMaxLength = 500;
    }
}
