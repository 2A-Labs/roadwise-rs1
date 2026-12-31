using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Infrastructure.Database.Configurations.TheoryTests;

public sealed class VideoLessonConfiguration : IEntityTypeConfiguration<VideoLessonEntity>
{
    public void Configure(EntityTypeBuilder<VideoLessonEntity> b)
    {
        b.ToTable("VideoLessons");

        b.HasKey(x => x.Id);

        b.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(VideoLessonEntity.Constraints.TitleMaxLength);

        b.Property(x => x.Description)
            .HasMaxLength(VideoLessonEntity.Constraints.DescriptionMaxLength);

        b.Property(x => x.VideoPath)
            .IsRequired()
            .HasMaxLength(VideoLessonEntity.Constraints.VideoPathMaxLength);

        b.HasOne(x => x.QuestionCategory)
            .WithMany()
            .HasForeignKey(x => x.QuestionCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
