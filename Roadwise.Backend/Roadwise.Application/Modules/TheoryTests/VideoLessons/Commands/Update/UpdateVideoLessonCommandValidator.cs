using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Update;

public sealed class UpdateVideoLessonCommandValidator : AbstractValidator<UpdateVideoLessonCommand>
{
    private const long MaxMegabytes = VideoLessonEntity.Constraints.VideoMaxBytes / (1024 * 1024);

    public UpdateVideoLessonCommandValidator()
    {
        // Same rules as Create, except that the video is optional.
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Naziv lekcije je obavezan.")
            .Must(t => t.Trim().Length <= VideoLessonEntity.Constraints.TitleMaxLength)
                .WithMessage($"Naziv lekcije može imati najviše {VideoLessonEntity.Constraints.TitleMaxLength} znakova.");

        RuleFor(x => x.Description)
            .MaximumLength(VideoLessonEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {VideoLessonEntity.Constraints.DescriptionMaxLength} znakova.");

        RuleFor(x => x.QuestionCategoryId)
            .GreaterThan(0).WithMessage("Oblast je obavezna.");

        When(x => x.HasNewVideo, () =>
        {
            RuleFor(x => x.DurationSeconds)
                .InclusiveBetween(1, VideoLessonEntity.Constraints.DurationSecondsMax)
                    .WithMessage("Trajanje videa nije ispravno.");

            RuleFor(x => x.Length)
                .LessThanOrEqualTo(VideoLessonEntity.Constraints.VideoMaxBytes)
                    .WithMessage($"Video može imati najviše {MaxMegabytes} MB.")
                .OverridePropertyName("file");
        });
    }
}
