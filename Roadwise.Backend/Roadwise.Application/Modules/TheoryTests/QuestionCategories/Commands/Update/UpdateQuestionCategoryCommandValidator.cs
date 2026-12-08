using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Update;

public sealed class UpdateQuestionCategoryCommandValidator : AbstractValidator<UpdateQuestionCategoryCommand>
{
    public UpdateQuestionCategoryCommandValidator()
    {
        // Same rules as Create; whether the category exists is checked by the handler (404).
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("ID kategorije nije ispravan.");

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
