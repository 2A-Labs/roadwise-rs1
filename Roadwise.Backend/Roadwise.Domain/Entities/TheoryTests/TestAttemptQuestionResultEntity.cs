using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// The result of one question in a submitted attempt, saved when the attempt is scored (#44, #45).
/// Category name and points are copied, so renaming a category or changing a question later
/// does not change an old result. The result per category is the sum of these rows.
/// </summary>
public class TestAttemptQuestionResultEntity : BaseEntity
{
    public int TestAttemptId { get; set; }
    public TestAttemptEntity? TestAttempt { get; set; }

    public int QuestionId { get; set; }
    public QuestionEntity? Question { get; set; }

    public int QuestionCategoryId { get; set; }

    /// <summary>Category name at the moment of submitting.</summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>Points of the question at the moment of submitting.</summary>
    public int Points { get; set; }

    /// <summary>All correct answers marked and no wrong one (all or nothing).</summary>
    public bool IsCorrect { get; set; }
}
