namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;

public sealed class StartTestAttemptCommandValidator : AbstractValidator<StartTestAttemptCommand>
{
    public StartTestAttemptCommandValidator()
    {
        RuleFor(x => x.TheoryTestId)
            .GreaterThan(0).WithMessage("Test je obavezan.");
    }
}
