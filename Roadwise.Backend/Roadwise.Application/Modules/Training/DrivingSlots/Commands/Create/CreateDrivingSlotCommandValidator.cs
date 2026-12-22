namespace Roadwise.Application.Modules.Training.DrivingSlots.Commands.Create;

public sealed class CreateDrivingSlotCommandValidator : AbstractValidator<CreateDrivingSlotCommand>
{
    public CreateDrivingSlotCommandValidator()
    {
        RuleFor(x => x.StartsAtUtc)
            .NotEmpty().WithMessage("Početak termina je obavezan.");

        RuleFor(x => x.EndsAtUtc)
            .GreaterThan(x => x.StartsAtUtc).WithMessage("Kraj termina mora biti poslije početka.");
    }
}
