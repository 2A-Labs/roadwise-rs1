namespace Roadwise.Application.Modules.Training.TrainingPackages.Commands.Create;

/// <summary>
/// An instructor adds a new training package, e.g. "B kategorija – standard".
/// </summary>
public sealed class CreateTrainingPackageCommand : IRequest<int>
{
    /// <summary>Unique name (case-insensitive), at most 100 characters.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>An active license category (see LicenseCategories).</summary>
    public int LicenseCategoryId { get; set; }

    /// <summary>Price of the whole package, greater than 0.</summary>
    public decimal Price { get; set; }

    /// <summary>Code of an active currency (see Currencies), e.g. "BAM".</summary>
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>Number of driving lessons, at least 1.</summary>
    public int DrivingLessons { get; set; }

    /// <summary>Number of theory lessons, 0 or more.</summary>
    public int TheoryLessons { get; set; }

    public bool IsEnabled { get; set; } = true;
}
