using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;


public class QuestionCategoryEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Points every question of this category is worth, e.g. signs 3, theory 2, intersections 5, first aid 1.
    /// A question copies them when it is added (see QuestionEntity.Points).
    /// </summary>
    public int Points { get; set; }
    public static class Constraints
    {
        public const int DescriptionMaxLength= 300;

        public const int NameMaxLength = 50;

        public const int PointsMin = 1;

        public const int PointsMax = 5;
    }
}

