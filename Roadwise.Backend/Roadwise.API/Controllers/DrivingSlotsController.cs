using Roadwise.Application.Modules.Training.DrivingSlots.Commands.Create;
using Roadwise.Application.Modules.Training.DrivingSlots.Queries.ListMine;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Available driving slots. Instructors publish and browse their own slots.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Instructor)]
public class DrivingSlotsController(ISender sender) : ControllerBase
{
    /// <summary>Slots of the signed-in instructor in the given period.</summary>
    [HttpGet("mine")]
    public async Task<List<ListMyDrivingSlotsQueryDto>> ListMine([FromQuery] ListMyDrivingSlotsQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpPost]
    public async Task<ActionResult<int>> Create(CreateDrivingSlotCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }
}
