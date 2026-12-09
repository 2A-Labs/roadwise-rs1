using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Update;

public sealed class UpdateLicenseCategoryCommandValidator : AbstractValidator<UpdateLicenseCategoryCommand>
{
    public UpdateLicenseCategoryCommandValidator()
    {
        // Same rules as Create; whether the category exists is checked by the handler (404).
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("ID kategorije nije ispravan.");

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
