using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.List;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Theory tests. Only the owner (Admin) creates them;
/// the owner and candidates can read them (candidates only see published tests, see the handler).
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize]
public class TheoryTestsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<ListTheoryTestsQueryDto>> List([FromQuery] ListTheoryTestsQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<ActionResult<int>> Create(CreateTheoryTestCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        // GetById comes with #33 (edit and delete); until then 201 without a Location header.
        return StatusCode(StatusCodes.Status201Created, new { id });
    }
}
