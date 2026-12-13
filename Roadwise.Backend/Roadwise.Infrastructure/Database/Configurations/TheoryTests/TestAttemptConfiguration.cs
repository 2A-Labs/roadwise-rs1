using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class TestAttemptConfiguration : IEntityTypeConfiguration<TestAttemptEntity>
{
    public void Configure(EntityTypeBuilder<TestAttemptEntity> b)
    {
        b.ToTable("TestAttempts");

        b.HasKey(x => x.Id);

        // At most one unfinished (Status = InProgress) attempt per candidate. Start closes the old one first,
        // but only the database can stop two Start requests sent at the same moment.
        b.HasIndex(x => x.CandidateId)
            .IsUnique()
            .HasFilter("[Status] = 0 AND [IsDeleted] = 0");

        b.HasOne(x => x.Candidate)
            .WithMany()
            .HasForeignKey(x => x.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.TheoryTest)
            .WithMany()
            .HasForeignKey(x => x.TheoryTestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
