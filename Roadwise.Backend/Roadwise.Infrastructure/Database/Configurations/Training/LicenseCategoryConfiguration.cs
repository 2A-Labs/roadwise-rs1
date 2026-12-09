using Roadwise.Domain.Entities.Training;

namespace Roadwise.Infrastructure.Database.Configurations.Training;

public sealed class LicenseCategoryConfiguration : IEntityTypeConfiguration<LicenseCategoryEntity>
{
    public void Configure(EntityTypeBuilder<LicenseCategoryEntity> b)
    {
        b.ToTable("LicenseCategories");

        b.HasKey(x => x.Id);

        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(LicenseCategoryEntity.Constraints.NameMaxLength);

        b.Property(x => x.Description)
           .HasMaxLength(LicenseCategoryEntity.Constraints.DescriptionMaxLength);

    }
}
