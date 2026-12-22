namespace Roadwise.Application.Modules.Training.DrivingSlots.Queries.ListMine;

public sealed class ListMyDrivingSlotsQueryDto
{
    public required int Id { get; init; }
    public required DateTime StartsAtUtc { get; init; }
    public required DateTime EndsAtUtc { get; init; }
}
