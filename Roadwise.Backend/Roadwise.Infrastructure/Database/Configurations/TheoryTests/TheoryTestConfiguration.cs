using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class TheoryTestConfiguration : IEntityTypeConfiguration<TheoryTestEntity>
{
    public void Configure(EntityTypeBuilder<TheoryTestEntity> b)
    {
        b.ToTable("TheoryTests");

        b.HasKey(x => x.Id);

        b.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(TheoryTestEntity.Constraints.TitleMaxLength);

        b.Property(x => x.Description)
            .HasMaxLength(TheoryTestEntity.Constraints.DescriptionMaxLength);

        b.Property(x => x.Status)
            .HasConversion<int>();

        // Candidates always filter by Status = Published.
        b.HasIndex(x => x.Status);
    }
}
