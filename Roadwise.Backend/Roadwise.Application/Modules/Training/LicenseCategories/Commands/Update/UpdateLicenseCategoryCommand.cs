namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Update;

public sealed class UpdateLicenseCategoryCommand : IRequest<Unit>
{
    /// <summary>Comes from the route (PUT /LicenseCategories/{id}), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Minimum candidate age for this category (16–24).</summary>
    public int MinimumAge { get; set; }
    public bool IsEnabled { get; set; }
}
