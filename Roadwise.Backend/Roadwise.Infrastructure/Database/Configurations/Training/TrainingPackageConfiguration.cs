using Roadwise.Domain.Entities.Training;

namespace Roadwise.Infrastructure.Database.Configurations.Training;

public sealed class TrainingPackageConfiguration : IEntityTypeConfiguration<TrainingPackageEntity>
{
    public void Configure(EntityTypeBuilder<TrainingPackageEntity> b)
    {
        b.ToTable("TrainingPackages");

        b.HasKey(x => x.Id);

        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(TrainingPackageEntity.Constraints.NameMaxLength);

        // Restrict: a category or currency that a package uses cannot be hard-deleted.
        b.HasOne(x => x.LicenseCategory)
            .WithMany()
            .HasForeignKey(x => x.LicenseCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
