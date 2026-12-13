using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;

namespace Roadwise.API.Controllers;

/// <summary>
/// Attempts of candidates at theory tests. Only candidates use these endpoints,
/// and each candidate only sees their own attempts (the handlers check both).
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize]
public class TestAttemptsController(ISender sender) : ControllerBase
{
    /// <summary>Starts a published test → 201 { id }. Closes the candidate's other unfinished attempt, if any.</summary>
    [HttpPost]
    public async Task<ActionResult<int>> Start(StartTestAttemptCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    /// <summary>An unfinished attempt with its questions (without the correct answers).</summary>
    [HttpGet("{id:int}")]
    public async Task<GetTestAttemptByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTestAttemptByIdQuery { Id = id }, ct);
        return result;
    }
}
