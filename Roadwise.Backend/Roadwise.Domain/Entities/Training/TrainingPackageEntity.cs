using Roadwise.Domain.Common;
using Roadwise.Domain.Entities.Finance;

namespace Roadwise.Domain.Entities.Training;

/// <summary>
/// A training package that a driving school offers, e.g. "B kategorija – standard":
/// 35 driving lessons and 40 theory lessons for 1.200 KM.
/// </summary>
public class TrainingPackageEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public int LicenseCategoryId { get; set; }
    public LicenseCategoryEntity? LicenseCategory { get; set; }

    /// <summary>Price of the whole package, in the package's currency.</summary>
    public decimal Price { get; set; }

    public int CurrencyId { get; set; }
    public CurrencyEntity? Currency { get; set; }

    /// <summary>Number of practical driving lessons (school hours) included in the package.</summary>
    public int DrivingLessons { get; set; }

    /// <summary>Number of theory lessons (school hours) included in the package.</summary>
    public int TheoryLessons { get; set; }

    /// <summary>Disabled packages stay in the database but cannot be picked for new enrollments.</summary>
    public bool IsEnabled { get; set; }

    public static class Constraints
    {
        public const int NameMaxLength = 100;

        public const decimal PriceMax = 100_000m;

        public const int LessonsMax = 200;
    }
}
