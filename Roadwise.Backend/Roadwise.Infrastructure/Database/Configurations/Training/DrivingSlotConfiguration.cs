using Roadwise.Domain.Entities.Training;

namespace Roadwise.Infrastructure.Database.Configurations.Training;

public sealed class DrivingSlotConfiguration : IEntityTypeConfiguration<DrivingSlotEntity>
{
    public void Configure(EntityTypeBuilder<DrivingSlotEntity> b)
    {
        b.ToTable("DrivingSlots");

        b.HasKey(x => x.Id);

        // Slots are always read for one instructor and a range of dates.
        b.HasIndex(x => new { x.InstructorId, x.StartsAtUtc });

        b.HasOne(x => x.Instructor)
            .WithMany()
            .HasForeignKey(x => x.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
