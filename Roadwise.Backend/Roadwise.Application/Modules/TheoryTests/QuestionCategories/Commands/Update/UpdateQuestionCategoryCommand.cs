namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Update;

public sealed class UpdateQuestionCategoryCommand : IRequest<Unit>
{
    /// <summary>Comes from the route (PUT /QuestionCategories/{id}), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Points every question of this category is worth (1–5).</summary>
    public int Points { get; set; }
    public bool IsEnabled { get; set; }
}
