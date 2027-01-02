using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class LearningDocumentConfiguration : IEntityTypeConfiguration<LearningDocumentEntity>
{
    public void Configure(EntityTypeBuilder<LearningDocumentEntity> b)
    {
        b.ToTable("LearningDocuments");

        b.HasKey(x => x.Id);

        b.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(LearningDocumentEntity.Constraints.TitleMaxLength);

        b.Property(x => x.Description)
            .HasMaxLength(LearningDocumentEntity.Constraints.DescriptionMaxLength);

        b.Property(x => x.FilePath)
            .IsRequired()
            .HasMaxLength(LearningDocumentEntity.Constraints.FilePathMaxLength);

        b.HasOne(x => x.QuestionCategory)
            .WithMany()
            .HasForeignKey(x => x.QuestionCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
