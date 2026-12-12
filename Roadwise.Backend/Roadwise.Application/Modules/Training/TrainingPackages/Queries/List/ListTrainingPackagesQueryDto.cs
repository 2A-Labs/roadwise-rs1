namespace Roadwise.Application.Modules.Training.TrainingPackages.Queries.List;

public sealed class ListTrainingPackagesQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required int LicenseCategoryId { get; init; }
    public required string LicenseCategoryName { get; init; }
    public required decimal Price { get; init; }
    public required string CurrencyCode { get; init; }
    public required int DrivingLessons { get; init; }
    public required int TheoryLessons { get; init; }
    public required bool IsEnabled { get; init; }
}
