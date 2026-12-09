using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.TrainingPackages.Commands.Create;

public sealed class CreateTrainingPackageCommandValidator : AbstractValidator<CreateTrainingPackageCommand>
{
    public CreateTrainingPackageCommandValidator()
    {
        // Only the request itself is checked here (no database access, see ValidationBehavior).
        // A duplicate name, the category and the currency are checked by the handler.
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Naziv paketa je obavezan.")
            .Must(n => n.Trim().Length <= TrainingPackageEntity.Constraints.NameMaxLength)
                .WithMessage($"Naziv paketa može imati najviše {TrainingPackageEntity.Constraints.NameMaxLength} znakova.");

        RuleFor(x => x.LicenseCategoryId)
            .GreaterThan(0).WithMessage("Kategorija je obavezna.");

        RuleFor(x => x.CurrencyCode)
            .NotEmpty().WithMessage("Valuta je obavezna.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Cijena mora biti veća od 0.")
            .LessThanOrEqualTo(TrainingPackageEntity.Constraints.PriceMax)
                .WithMessage($"Cijena može biti najviše {TrainingPackageEntity.Constraints.PriceMax}.");

        RuleFor(x => x.DrivingLessons)
            .InclusiveBetween(1, TrainingPackageEntity.Constraints.LessonsMax)
                .WithMessage($"Broj časova vožnje mora biti između 1 i {TrainingPackageEntity.Constraints.LessonsMax}.");

        RuleFor(x => x.TheoryLessons)
            .InclusiveBetween(0, TrainingPackageEntity.Constraints.LessonsMax)
                .WithMessage($"Broj časova teorije mora biti između 0 i {TrainingPackageEntity.Constraints.LessonsMax}.");
    }
}
