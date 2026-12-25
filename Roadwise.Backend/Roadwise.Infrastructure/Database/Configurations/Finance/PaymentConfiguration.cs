using Roadwise.Domain.Entities.Finance;

namespace Roadwise.Infrastructure.Database.Configurations.Finance;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<PaymentEntity>
{
    public void Configure(EntityTypeBuilder<PaymentEntity> b)
    {
        b.ToTable("Payments");

        b.HasKey(x => x.Id);

        // Restrict: an enrollment that has payments cannot be hard-deleted.
        b.HasOne(x => x.Enrollment)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.EnrollmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
