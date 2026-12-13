using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Update;

public sealed class UpdateTheoryTestCommandValidator : AbstractValidator<UpdateTheoryTestCommand>
{
    public UpdateTheoryTestCommandValidator()
    {
        // Same rules as Create; existence and status are checked by the handler (404 / 409).
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("ID testa nije ispravan.");

        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Naziv testa je obavezan.")
            .Must(t => t.Trim().Length <= TheoryTestEntity.Constraints.TitleMaxLength)
                .WithMessage($"Naziv testa može imati najviše {TheoryTestEntity.Constraints.TitleMaxLength} znakova.");

        RuleFor(x => x.Description)
            .MaximumLength(TheoryTestEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {TheoryTestEntity.Constraints.DescriptionMaxLength} znakova.");

        RuleFor(x => x.PassPercentage)
            .InclusiveBetween(TheoryTestEntity.Constraints.PassPercentageMin, TheoryTestEntity.Constraints.PassPercentageMax)
                .WithMessage($"Prag prolaznosti mora biti između {TheoryTestEntity.Constraints.PassPercentageMin} i {TheoryTestEntity.Constraints.PassPercentageMax} %.");

        RuleFor(x => x.TimeLimitMinutes)
            .InclusiveBetween(TheoryTestEntity.Constraints.TimeLimitMinutesMin, TheoryTestEntity.Constraints.TimeLimitMinutesMax)
                .When(x => x.TimeLimitMinutes is not null)
                .WithMessage($"Trajanje mora biti između {TheoryTestEntity.Constraints.TimeLimitMinutesMin} i {TheoryTestEntity.Constraints.TimeLimitMinutesMax} minuta.");
    }
}
