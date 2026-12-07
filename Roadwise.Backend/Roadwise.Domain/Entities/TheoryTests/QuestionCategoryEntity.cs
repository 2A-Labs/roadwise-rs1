using Roadwise.Domain.Common;

namespace Roadwise.Domain.Entities.TheoryTests;


public class QuestionCategoryEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public static class Constraints
    {
        public const int DescriptionMaxLength= 300;

        public const int NameMaxLength = 50;
    }
}

