using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// One answer the candidate marked in an attempt. A question can have more than one correct answer,
/// so a question can have more than one row here (one per marked answer).
/// </summary>
public class TestAttemptAnswerEntity : BaseEntity
{
    public int TestAttemptId { get; set; }
    public TestAttemptEntity? TestAttempt { get; set; }

    /// <summary>Stored together with AnswerId, so all answers of one question are easy to find and replace.</summary>
    public int QuestionId { get; set; }
    public QuestionEntity? Question { get; set; }

    public int AnswerId { get; set; }
    public AnswerEntity? Answer { get; set; }
}
