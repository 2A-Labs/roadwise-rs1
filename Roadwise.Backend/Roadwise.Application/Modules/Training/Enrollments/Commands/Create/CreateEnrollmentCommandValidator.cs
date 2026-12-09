namespace Roadwise.Application.Modules.Training.Enrollments.Commands.Create;

public sealed class CreateEnrollmentCommandValidator : AbstractValidator<CreateEnrollmentCommand>
{
    public CreateEnrollmentCommandValidator()
    {
        RuleFor(x => x.CandidateId)
            .GreaterThan(0).WithMessage("Kandidat je obavezan.");

        RuleFor(x => x.TrainingPackageId)
            .GreaterThan(0).WithMessage("Paket je obavezan.");
    }
}
