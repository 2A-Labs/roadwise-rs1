using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class TestAttemptAnswerConfiguration : IEntityTypeConfiguration<TestAttemptAnswerEntity>
{
    public void Configure(EntityTypeBuilder<TestAttemptAnswerEntity> b)
    {
        b.ToTable("TestAttemptAnswers");

        b.HasKey(x => x.Id);

        // The same answer can be marked only once in an attempt.
        b.HasIndex(x => new { x.TestAttemptId, x.AnswerId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // Answers are always read and replaced per attempt and question.
        b.HasIndex(x => new { x.TestAttemptId, x.QuestionId });

        b.HasOne(x => x.TestAttempt)
            .WithMany()
            .HasForeignKey(x => x.TestAttemptId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Question)
            .WithMany()
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Answer)
            .WithMany()
            .HasForeignKey(x => x.AnswerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
