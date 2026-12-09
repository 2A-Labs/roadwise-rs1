namespace Roadwise.Application.Modules.Training.LicenseCategories.Queries.GetById;

public sealed class GetLicenseCategoryByIdQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required int MinimumAge { get; init; }
    public required bool IsEnabled { get; init; }
}
