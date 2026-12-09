namespace Roadwise.Application.Modules.Training.LicenseCategories.Queries.List;

public sealed class ListLicenseCategoriesQuery : BasePagedQuery<ListLicenseCategoriesQueryDto>
{
    /// <summary>Part of the name (optional).</summary>
    public string? Search { get; init; }

    /// <summary>true = only enabled, false = only disabled, null = all (optional).</summary>
    public bool? IsEnabled { get; init; }
}
