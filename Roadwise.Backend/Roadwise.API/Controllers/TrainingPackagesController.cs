using Roadwise.Application.Modules.Training.TrainingPackages.Commands.Create;
using Roadwise.Application.Modules.Training.TrainingPackages.Queries.List;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Training packages (category, price, currency, number of lessons).
/// Any signed-in user can read; only instructors can add packages.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize]
public class TrainingPackagesController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<ListTrainingPackagesQueryDto>> List([FromQuery] ListTrainingPackagesQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.Instructor)]
    public async Task<ActionResult<int>> Create(CreateTrainingPackageCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }
}
