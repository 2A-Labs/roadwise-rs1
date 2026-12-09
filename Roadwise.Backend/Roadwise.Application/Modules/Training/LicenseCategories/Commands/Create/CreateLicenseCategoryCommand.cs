namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Create;

/// <summary>
/// Adds a new license category (e.g. "B"). Only the owner (Admin) can do this.
/// </summary>
public sealed class CreateLicenseCategoryCommand : IRequest<int>
{
    /// <summary>Unique name (case-insensitive), at most 50 characters.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description, at most 300 characters.</summary>
    public string? Description { get; set; }

    /// <summary>Minimum candidate age for this category (16–24).</summary>
    public int MinimumAge { get; set; }

    /// <summary>Disabled categories stay in the database but cannot be picked for new training packages.</summary>
    public bool IsEnabled { get; set; } = true;
}
