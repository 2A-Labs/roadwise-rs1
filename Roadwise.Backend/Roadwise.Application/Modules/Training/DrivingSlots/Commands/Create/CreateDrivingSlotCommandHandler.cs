using Roadwise.Domain.Entities.Training;

namespace Roadwise.Application.Modules.Training.DrivingSlots.Commands.Create;

public sealed class CreateDrivingSlotCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<CreateDrivingSlotCommand, int>
{
    public async Task<int> Handle(CreateDrivingSlotCommand request, CancellationToken ct)
    {
        if (!currentUser.IsInstructor || currentUser.UserId is not int instructorId)
            throw new RoadwiseForbiddenException("Samo instruktori mogu objaviti termine.");

        if (request.StartsAtUtc <= time.GetUtcNow().UtcDateTime)
            throw new RoadwiseConflictException("Termin mora biti u budućnosti.");

        // Overlapping slots are not rejected yet, that is issue #20.
        var slot = new DrivingSlotEntity
        {
            InstructorId = instructorId,
            StartsAtUtc = request.StartsAtUtc,
            EndsAtUtc = request.EndsAtUtc
        };

        ctx.DrivingSlots.Add(slot);
        await ctx.SaveChangesAsync(ct);

        return slot.Id;
    }
}
