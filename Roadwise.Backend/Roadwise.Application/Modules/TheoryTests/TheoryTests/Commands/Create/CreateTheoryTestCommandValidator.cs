using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;

public sealed class CreateTheoryTestCommandValidator : AbstractValidator<CreateTheoryTestCommand>
{
    public CreateTheoryTestCommandValidator()
    {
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
