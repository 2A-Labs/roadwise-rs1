using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetById;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.GetResult;
using Roadwise.Application.Modules.TheoryTests.TestAttempts.Queries.List;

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
    /// <summary>Test history (#46): the candidate's own submitted attempts, newest first, paged.</summary>
    [HttpGet]
    public async Task<PageResult<ListMyTestAttemptsQueryDto>> List([FromQuery] ListMyTestAttemptsQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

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

    /// <summary>
    /// Saves the whole selection for one question (replaces the old one; an empty list clears it) → 204.
    /// 409 if the attempt is closed, 400 if an answer is not from this question.
    /// </summary>
    [HttpPut("{id:int}/Questions/{questionId:int}")]
    public async Task SaveAnswer(int id, int questionId, SaveAttemptAnswerCommand command, CancellationToken ct)
    {
        // Ids from the route win over anything in the body.
        command.TestAttemptId = id;
        command.QuestionId = questionId;
        await sender.Send(command, ct);
    }

    /// <summary>Hands in the attempt (unanswered questions are allowed) → 204; 409 if it is already finished.</summary>
    [HttpPost("{id:int}/Submit")]
    public async Task Submit(int id, CancellationToken ct)
    {
        await sender.Send(new SubmitTestAttemptCommand { Id = id }, ct);
    }

    /// <summary>
    /// Result of the candidate's own submitted attempt (#45): score, pass status, result per category and mistakes (#47).
    /// 404 for someone else's attempt, 409 if it is not submitted.
    /// </summary>
    [HttpGet("{id:int}/Result")]
    public async Task<GetTestAttemptResultQueryDto> GetResult(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTestAttemptResultQuery { Id = id }, ct);
        return result;
    }
}
