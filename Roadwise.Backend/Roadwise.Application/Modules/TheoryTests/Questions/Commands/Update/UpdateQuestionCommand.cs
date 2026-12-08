namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Update;

/// <summary>
/// Changes a question and replaces all its answers. Only the owner (Admin),
/// and only while the test is not published. The position in the test stays the same.
/// </summary>
public sealed class UpdateQuestionCommand : IRequest<Unit>
{
    /// <summary>Comes from the route (PUT /TheoryTests/{testId}/Questions/{id}).</summary>
    [JsonIgnore]
    public int TheoryTestId { get; set; }

    /// <summary>Comes from the route.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    /// <summary>A new category must be enabled; the current one may stay even if it was disabled meanwhile.</summary>
    public int QuestionCategoryId { get; set; }

    /// <summary>Required, at most 1000 characters.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>2–4 answers, at least one correct. They replace the old answers.</summary>
    public List<UpdateQuestionAnswerItem> Answers { get; set; } = [];
}

public sealed class UpdateQuestionAnswerItem
{
    /// <summary>Required, at most 500 characters.</summary>
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
