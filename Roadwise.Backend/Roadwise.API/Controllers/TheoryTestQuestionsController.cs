using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.Questions.Queries.List;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Questions of one theory test. Owner (Admin) only: the list shows the correct answers.
/// Candidates get questions later through a test attempt, without the correct answers (#41).
/// </summary>
[ApiController]
[Route("TheoryTests/{testId:int}/Questions")]
[Authorize(Policy = PolicyNames.Admin)]
public class TheoryTestQuestionsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<ListQuestionsQueryDto>> List(int testId, [FromQuery] ListQuestionsQuery query, CancellationToken ct)
    {
        query.TheoryTestId = testId;
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpPost]
    public async Task<ActionResult<int>> Create(int testId, CreateQuestionCommand command, CancellationToken ct)
    {
        // Test id from the route wins over anything in the body.
        command.TheoryTestId = testId;
        int id = await sender.Send(command, ct);
        return Ok(new { id });
    }
}
