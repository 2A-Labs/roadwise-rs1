namespace Roadwise.Application.Modules.Training.DrivingSlots.Queries.ListMine;

public sealed class ListMyDrivingSlotsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<ListMyDrivingSlotsQuery, List<ListMyDrivingSlotsQueryDto>>
{
    public async Task<List<ListMyDrivingSlotsQueryDto>> Handle(ListMyDrivingSlotsQuery request, CancellationToken ct)
    {
        return await ctx.DrivingSlots
            .AsNoTracking()
            .Where(x => x.InstructorId == currentUser.UserId)
            .Where(x => x.StartsAtUtc >= request.FromUtc && x.StartsAtUtc < request.ToUtc)
            .OrderBy(x => x.StartsAtUtc)
            .Select(x => new ListMyDrivingSlotsQueryDto
            {
                Id = x.Id,
                StartsAtUtc = x.StartsAtUtc,
                EndsAtUtc = x.EndsAtUtc
            })
            .ToListAsync(ct);
    }
}
