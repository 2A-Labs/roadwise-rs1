namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetResult;

public sealed class GetTestAttemptResultQueryDto
{
    public required int Id { get; init; }
    public required int TheoryTestId { get; init; }
    public required string TheoryTestTitle { get; init; }
    public required DateTime SubmittedAtUtc { get; init; }

    /// <summary>Seconds from start to submit ("Time used 31:05").</summary>
    public required int TimeUsedSeconds { get; init; }

    /// <summary>Time limit of this attempt ("of 45:00"); null = no time limit.</summary>
    public int? TimeLimitMinutes { get; init; }

    public required int Score { get; init; }
    public required int MaxScore { get; init; }

    /// <summary>Score in percent, rounded down (80.9 % is shown as 80 %).</summary>
    public required int Percentage { get; init; }

    /// <summary>Pass threshold at the moment of submitting.</summary>
    public required int PassPercentage { get; init; }
    public required bool Passed { get; init; }

    public required int CorrectCount { get; init; }
    public required int QuestionCount { get; init; }

    /// <summary>Result per question category, in alphabetical order.</summary>
    public required List<CategoryResultDto> Categories { get; init; }

    /// <summary>Questions without points, in test order (#47): the candidate's answers next to the correct ones.</summary>
    public required List<MistakeDto> Mistakes { get; init; }
}

public sealed class MistakeDto
{
    public required int QuestionId { get; init; }

    /// <summary>Position of the question in the test (1, 2, 3...).</summary>
    public required int OrderNumber { get; init; }
    public required string Text { get; init; }
    public string? ImagePath { get; init; }

    /// <summary>Texts of the marked answers; empty if the question was not answered.</summary>
    public required List<string> MarkedAnswers { get; init; }
    public required List<string> CorrectAnswers { get; init; }
}

public sealed class CategoryResultDto
{
    public required string Name { get; init; }
    public required int Score { get; init; }
    public required int MaxScore { get; init; }
    public required int CorrectCount { get; init; }
    public required int QuestionCount { get; init; }
}
