namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;

/// <summary>
/// Creates a new theory test as a Draft. Only the owner (Admin) can do this.
/// Questions are added later (#34), publishing is a separate step (#37).
/// </summary>
public sealed class CreateTheoryTestCommand : IRequest<int>
{
    /// <summary>Required, at most 100 characters.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional, at most 500 characters.</summary>
    public string? Description { get; set; }

    /// <summary>Pass threshold in percent (1–100).</summary>
    public int PassPercentage { get; set; }

    /// <summary>Optional time for one attempt, in minutes (1–180). Null = no time limit.</summary>
    public int? TimeLimitMinutes { get; set; }
}
