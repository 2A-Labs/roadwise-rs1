namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;

/// <summary>
/// Adds a question with its answers to a theory test. Only the owner (Admin),
/// and only while the test is not published. The question goes to the end of the test.
/// </summary>
public sealed class CreateQuestionCommand : IRequest<int>
{
    /// <summary>Comes from the route (POST /TheoryTests/{testId}/Questions), not from the body.</summary>
    [JsonIgnore]
    public int TheoryTestId { get; set; }

    /// <summary>Must be an existing, enabled category. The question gets the category's points.</summary>
    public int QuestionCategoryId { get; set; }

    /// <summary>Required, at most 1000 characters.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>2–4 answers, at least one correct. Saved in the order they are sent.</summary>
    public List<CreateQuestionAnswerItem> Answers { get; set; } = [];
}

public sealed class CreateQuestionAnswerItem
{
    /// <summary>Required, at most 500 characters.</summary>
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
