using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Create;

public sealed class CreateLicenseCategoryCommandValidator : AbstractValidator<CreateLicenseCategoryCommand>
{
    public CreateLicenseCategoryCommandValidator()
    {
        // Only the request itself is checked here (no database access, see ValidationBehavior).
        // A duplicate name is checked by the handler (409).
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Naziv kategorije je obavezan.")
            .Must(n => n.Trim().Length <= LicenseCategoryEntity.Constraints.NameMaxLength)
                .WithMessage($"Naziv kategorije može imati najviše {LicenseCategoryEntity.Constraints.NameMaxLength} znakova.");

        RuleFor(x => x.Description)
            .MaximumLength(LicenseCategoryEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {LicenseCategoryEntity.Constraints.DescriptionMaxLength} znakova.");

        RuleFor(x => x.MinimumAge)
            .InclusiveBetween(LicenseCategoryEntity.Constraints.MinimumAgeMin, LicenseCategoryEntity.Constraints.MinimumAgeMax)
                .WithMessage($"Minimalna dob mora biti između {LicenseCategoryEntity.Constraints.MinimumAgeMin} i {LicenseCategoryEntity.Constraints.MinimumAgeMax}.");
    }
}
