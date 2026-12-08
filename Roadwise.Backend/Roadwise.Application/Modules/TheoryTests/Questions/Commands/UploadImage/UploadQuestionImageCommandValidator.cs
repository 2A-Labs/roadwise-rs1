using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.UploadImage;

public sealed class UploadQuestionImageCommandValidator : AbstractValidator<UploadQuestionImageCommand>
{
    private const int MaxMegabytes = (int)(QuestionEntity.Constraints.ImageMaxBytes / (1024 * 1024));

    public UploadQuestionImageCommandValidator()
    {
        // Only the size here; the real file type is checked by the handler from the file's first bytes.
        RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("Slika je obavezna.")
            .LessThanOrEqualTo(QuestionEntity.Constraints.ImageMaxBytes)
                .WithMessage($"Slika može imati najviše {MaxMegabytes} MB.")
            .OverridePropertyName("file");
    }
}
