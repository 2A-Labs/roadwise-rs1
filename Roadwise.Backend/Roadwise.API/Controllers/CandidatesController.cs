using Roadwise.Application.Modules.Candidates.Commands.Create;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Candidates of the driving school. Only instructors can manage them.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Instructor)]
public class CandidatesController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<int>> Create(CreateCandidateCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }
}
