namespace Roadwise.Application.Modules.Training.DrivingSlots.Queries.ListMine;

/// <summary>
/// Slots of the signed-in instructor that start in the given period (one day has only a few, so no paging).
/// The client sends the period in UTC, because only the client knows when the user's day starts.
/// </summary>
public sealed class ListMyDrivingSlotsQuery : IRequest<List<ListMyDrivingSlotsQueryDto>>
{
    /// <summary>Start of the period (included).</summary>
    public DateTime FromUtc { get; init; }

    /// <summary>End of the period (not included).</summary>
    public DateTime ToUtc { get; init; }
}
