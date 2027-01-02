using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.LearningDocuments.Commands.Create;

public sealed class CreateLearningDocumentCommandValidator : AbstractValidator<CreateLearningDocumentCommand>
{
    private const long MaxMegabytes = LearningDocumentEntity.Constraints.FileMaxBytes / (1024 * 1024);

    public CreateLearningDocumentCommandValidator()
    {
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Naziv dokumenta je obavezan.")
            .Must(t => t.Trim().Length <= LearningDocumentEntity.Constraints.TitleMaxLength)
                .WithMessage($"Naziv dokumenta može imati najviše {LearningDocumentEntity.Constraints.TitleMaxLength} znakova.");

        RuleFor(x => x.Description)
            .MaximumLength(LearningDocumentEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {LearningDocumentEntity.Constraints.DescriptionMaxLength} znakova.");

        RuleFor(x => x.QuestionCategoryId)
            .GreaterThan(0).WithMessage("Oblast je obavezna.");

        // Only the size here; the real file type is checked by the handler from the file's first bytes.
        RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("Dokument je obavezan.")
            .LessThanOrEqualTo(LearningDocumentEntity.Constraints.FileMaxBytes)
                .WithMessage($"Dokument može imati najviše {MaxMegabytes} MB.")
            .OverridePropertyName("file");
    }
}
