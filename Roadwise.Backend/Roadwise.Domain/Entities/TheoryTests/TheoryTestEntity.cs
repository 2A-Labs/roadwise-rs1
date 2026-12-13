using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>
/// A theory test the owner (Admin) prepares for candidates.
/// The pass threshold is a percentage, not points: the total points change while questions are added,
/// but the percentage stays correct.
/// </summary>
public class TheoryTestEntity : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Pass threshold in percent (1–100).</summary>
    public int PassPercentage { get; set; }

    /// <summary>Time for one attempt, in minutes. Null = no time limit.</summary>
    public int? TimeLimitMinutes { get; set; }

    public TheoryTestStatus Status { get; set; } = TheoryTestStatus.Draft;
    public DateTime? PublishedAtUtc { get; set; }

    public static class Constraints
    {
        public const int TitleMaxLength = 100;
        public const int DescriptionMaxLength = 500;
        public const int PassPercentageMin = 1;
        public const int PassPercentageMax = 100;
        public const int TimeLimitMinutesMin = 1;
        public const int TimeLimitMinutesMax = 180;
    }
}
