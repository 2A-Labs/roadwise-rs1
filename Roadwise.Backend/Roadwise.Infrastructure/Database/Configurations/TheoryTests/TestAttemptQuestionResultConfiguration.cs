using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class TestAttemptQuestionResultConfiguration : IEntityTypeConfiguration<TestAttemptQuestionResultEntity>
{
    public void Configure(EntityTypeBuilder<TestAttemptQuestionResultEntity> b)
    {
        b.ToTable("TestAttemptQuestionResults");

        b.HasKey(x => x.Id);

        b.Property(x => x.CategoryName)
            .IsRequired()
            .HasMaxLength(QuestionCategoryEntity.Constraints.NameMaxLength);

        // One result per question in an attempt.
        b.HasIndex(x => new { x.TestAttemptId, x.QuestionId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        b.HasOne(x => x.TestAttempt)
            .WithMany()
            .HasForeignKey(x => x.TestAttemptId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Question)
            .WithMany()
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
