using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Create;

public sealed class CreateQuestionCategoryCommandValidator : AbstractValidator<CreateQuestionCategoryCommand>
{
    public CreateQuestionCategoryCommandValidator()
    {
        // Only the request itself is checked here (no database access, see ValidationBehavior).
        // A duplicate name is checked by the handler (409).
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Naziv kategorije je obavezan.")
            .Must(n => n.Trim().Length <= QuestionCategoryEntity.Constraints.NameMaxLength)
                .WithMessage($"Naziv kategorije može imati najviše {QuestionCategoryEntity.Constraints.NameMaxLength} znakova.");

        RuleFor(x => x.Description)
            .MaximumLength(QuestionCategoryEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {QuestionCategoryEntity.Constraints.DescriptionMaxLength} znakova.");

        RuleFor(x => x.Points)
            .InclusiveBetween(QuestionCategoryEntity.Constraints.PointsMin, QuestionCategoryEntity.Constraints.PointsMax)
                .WithMessage($"Broj bodova mora biti između {QuestionCategoryEntity.Constraints.PointsMin} i {QuestionCategoryEntity.Constraints.PointsMax}.");
    }
}
