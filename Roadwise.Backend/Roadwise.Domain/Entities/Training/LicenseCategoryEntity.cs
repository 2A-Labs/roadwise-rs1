using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.Training;


public class LicenseCategoryEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Minimum age a candidate must have for this category, e.g. AM 16, B 18, C 21, D 24.
    /// </summary>
    public int MinimumAge { get; set; }
    public static class Constraints
    {
        public const int DescriptionMaxLength= 300;

        public const int NameMaxLength = 50;

        public const int MinimumAgeMin = 16;

        public const int MinimumAgeMax = 24;
    }
}

