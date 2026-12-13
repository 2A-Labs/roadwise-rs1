namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Update;

/// <summary>
/// Changes a theory test. Only the owner (Admin), and only while the test is not published.
/// The status is not changed here; publishing and unpublishing are separate steps (#37, #38).
/// </summary>
public sealed class UpdateTheoryTestCommand : IRequest<Unit>
{
    /// <summary>Comes from the route (PUT /TheoryTests/{id}), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PassPercentage { get; set; }
    public int? TimeLimitMinutes { get; set; }
}
