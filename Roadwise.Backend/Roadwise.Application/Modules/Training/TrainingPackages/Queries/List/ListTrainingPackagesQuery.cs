namespace Roadwise.Application.Modules.Training.TrainingPackages.Queries.List;

public sealed class ListTrainingPackagesQuery : BasePagedQuery<ListTrainingPackagesQueryDto>
{
    /// <summary>Part of the name (optional).</summary>
    public string? Search { get; init; }

    /// <summary>Only packages of this license category (optional).</summary>
    public int? LicenseCategoryId { get; init; }
}
