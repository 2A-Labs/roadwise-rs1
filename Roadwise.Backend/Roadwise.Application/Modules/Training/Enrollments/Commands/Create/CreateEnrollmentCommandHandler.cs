using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.Enrollments.Commands.Create;

public sealed class CreateEnrollmentCommandHandler(IAppDbContext ctx, TimeProvider time)
    : IRequestHandler<CreateEnrollmentCommand, int>
{
    public async Task<int> Handle(CreateEnrollmentCommand request, CancellationToken ct)
    {
        // The user must exist and be a candidate.
        var isCandidate = await ctx.Users.AnyAsync(x => x.Id == request.CandidateId && x.IsCandidate, ct);
        if (!isCandidate)
            throw new RoadwiseNotFoundException($"Kandidat (ID={request.CandidateId}) nije pronađen.");

        // Only an active package can be picked.
        var package = await ctx.TrainingPackages
            .FirstOrDefaultAsync(x => x.Id == request.TrainingPackageId && x.IsEnabled, ct);
        if (package is null)
            throw new RoadwiseConflictException("Odabrani paket ne postoji ili nije aktivan.");

        // The same package only once per candidate (also guarded by the unique index).
        var alreadyEnrolled = await ctx.Enrollments
            .AnyAsync(x => x.CandidateId == request.CandidateId && x.TrainingPackageId == request.TrainingPackageId, ct);
        if (alreadyEnrolled)
            throw new RoadwiseConflictException("Kandidat je već upisan u ovaj paket.");

        var enrollment = new EnrollmentEntity
        {
            CandidateId = request.CandidateId,
            TrainingPackageId = package.Id,
            Price = package.Price, // copied, see EnrollmentEntity.Price
            EnrolledAtUtc = time.GetUtcNow().UtcDateTime
        };

        ctx.Enrollments.Add(enrollment);
        await ctx.SaveChangesAsync(ct);

        return enrollment.Id;
    }
}
