namespace Roadwise.Application.Modules.Finance.Payments.Commands.Create;

public sealed class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator()
    {
        RuleFor(x => x.EnrollmentId)
            .GreaterThan(0).WithMessage("Paket je obavezan.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Iznos mora biti veći od 0.")
            .PrecisionScale(18, 2, true).WithMessage("Iznos može imati najviše 2 decimale.");
    }
}
