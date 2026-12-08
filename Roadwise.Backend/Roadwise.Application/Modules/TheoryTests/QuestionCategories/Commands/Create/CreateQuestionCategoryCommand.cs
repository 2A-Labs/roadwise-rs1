namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Create;

/// <summary>
/// Adds a new question category (e.g. "Raskrsnice"). Only the owner (Admin) can do this.
/// </summary>
public sealed class CreateQuestionCategoryCommand : IRequest<int>
{
    /// <summary>Unique name (case-insensitive), at most 50 characters.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description, at most 300 characters.</summary>
    public string? Description { get; set; }

    /// <summary>Points every question of this category is worth (1–5).</summary>
    public int Points { get; set; }

    /// <summary>Disabled categories stay in the database but cannot be picked for new questions.</summary>
    public bool IsEnabled { get; set; } = true;
}
