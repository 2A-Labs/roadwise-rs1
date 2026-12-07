using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class QuestionCategoryConfiguration : IEntityTypeConfiguration<QuestionCategoryEntity>
{
    public void Configure(EntityTypeBuilder<QuestionCategoryEntity> b)
    {
        b.ToTable("QuestionCategories");

        b.HasKey(x => x.Id);

        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(QuestionCategoryEntity.Constraints.NameMaxLength);

        b.Property(x => x.Description)
           .HasMaxLength(QuestionCategoryEntity.Constraints.DescriptionMaxLength);

    }
}
