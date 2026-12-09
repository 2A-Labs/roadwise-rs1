using Roadwise.Application.Modules.Candidates.Commands.Create;
using Roadwise.Application.Modules.Candidates.Queries.GetById;
using Roadwise.Application.Modules.Candidates.Queries.List;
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
    [HttpGet]
    public async Task<PageResult<ListCandidatesQueryDto>> List([FromQuery] ListCandidatesQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpGet("{id:int}")]
    public async Task<GetCandidateByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCandidateByIdQuery { Id = id }, ct);
        return result;
    }

    [HttpPost]
    public async Task<ActionResult<int>> Create(CreateCandidateCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }
}
