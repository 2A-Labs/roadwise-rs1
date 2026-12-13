using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;

public sealed class GetTestAttemptByIdQueryDto
{
    public required int Id { get; init; }
    public required int TheoryTestId { get; init; }
    public required string TheoryTestTitle { get; init; }
    public required TestAttemptStatus Status { get; init; }
    public required DateTime StartedAtUtc { get; init; }
    public required List<AttemptQuestionDto> Questions { get; init; }
}

public sealed class AttemptQuestionDto
{
    public required int Id { get; init; }
    public required string Text { get; init; }
    public string? ImagePath { get; init; }

    /// <summary>Area of the question, e.g. "Right of way" (name of its question category).</summary>
    public required string QuestionCategoryName { get; init; }
    public required int Points { get; init; }
    public required int OrderNumber { get; init; }
    public required List<AttemptAnswerDto> Answers { get; init; }

    /// <summary>Answers the candidate already marked (saved), so a refresh shows the same selection.</summary>
    public required List<int> SelectedAnswerIds { get; init; }
}

/// <summary>An offered answer. It has no IsCorrect on purpose: the candidate must not see the solution.</summary>
public sealed class AttemptAnswerDto
{
    public required int Id { get; init; }
    public required string Text { get; init; }
    public required int OrderNumber { get; init; }
}
