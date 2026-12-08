using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class QuestionConfiguration : IEntityTypeConfiguration<QuestionEntity>
{
    public void Configure(EntityTypeBuilder<QuestionEntity> b)
    {
        b.ToTable("Questions");

        b.HasKey(x => x.Id);

        b.Property(x => x.Text)
            .IsRequired()
            .HasMaxLength(QuestionEntity.Constraints.TextMaxLength);

        b.Property(x => x.ImagePath)
            .HasMaxLength(QuestionEntity.Constraints.ImagePathMaxLength);

        // Questions are always read per test, in their order.
        b.HasIndex(x => new { x.TheoryTestId, x.OrderNumber });

        // Restrict: we only soft delete, so a hard DELETE of a test or category with questions is a bug.
        b.HasOne(x => x.TheoryTest)
            .WithMany()
            .HasForeignKey(x => x.TheoryTestId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.QuestionCategory)
            .WithMany()
            .HasForeignKey(x => x.QuestionCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Answers)
            .WithOne(x => x.Question)
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
