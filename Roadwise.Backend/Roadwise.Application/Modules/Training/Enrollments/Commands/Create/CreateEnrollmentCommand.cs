namespace Roadwise.Application.Modules.Training.Enrollments.Commands.Create;

/// <summary>
/// An instructor enrolls a candidate in a training package.
/// </summary>
public sealed class CreateEnrollmentCommand : IRequest<int>
{
    public int CandidateId { get; set; }

    public int TrainingPackageId { get; set; }
}
