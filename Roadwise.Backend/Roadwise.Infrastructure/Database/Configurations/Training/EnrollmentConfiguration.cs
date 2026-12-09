using Roadwise.Domain.Entities.Training;

namespace Roadwise.Infrastructure.Database.Configurations.Training;

public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<EnrollmentEntity>
{
    public void Configure(EntityTypeBuilder<EnrollmentEntity> b)
    {
        b.ToTable("Enrollments");

        b.HasKey(x => x.Id);

        // A candidate can be enrolled in the same package only once.
        b.HasIndex(x => new { x.CandidateId, x.TrainingPackageId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        b.HasOne(x => x.Candidate)
            .WithMany()
            .HasForeignKey(x => x.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.TrainingPackage)
            .WithMany()
            .HasForeignKey(x => x.TrainingPackageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
