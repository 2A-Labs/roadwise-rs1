namespace Roadwise.Application.Modules.Training.DrivingSlots.Commands.Create;

/// <summary>
/// The signed-in instructor publishes a slot when they are available for a driving lesson.
/// </summary>
public sealed class CreateDrivingSlotCommand : IRequest<int>
{
    /// <summary>Start in UTC, must be in the future.</summary>
    public DateTime StartsAtUtc { get; set; }

    /// <summary>End in UTC, must be after the start.</summary>
    public DateTime EndsAtUtc { get; set; }
}
