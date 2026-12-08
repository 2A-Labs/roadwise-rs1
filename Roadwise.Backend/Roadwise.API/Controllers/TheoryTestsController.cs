using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.PublishTest;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.UnpublishTest;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Update;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.GetById;
using Roadwise.Application.Modules.TheoryTests.TheoryTests.Queries.List;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Theory tests. Only the owner (Admin) creates, edits and deletes them;
/// the owner and candidates can read them (candidates only see published tests, see the handlers).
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

    [HttpGet("{id:int}")]
    public async Task<GetTheoryTestByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTheoryTestByIdQuery { Id = id }, ct);
        return result;
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<ActionResult<int>> Create(CreateTheoryTestCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Update(int id, UpdateTheoryTestCommand command, CancellationToken ct)
    {
        // Id from the route wins over anything in the body.
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Delete(int id, CancellationToken ct)
    {
        await sender.Send(new DeleteTheoryTestCommand { Id = id }, ct);
    }

    /// <summary>Publishes a draft or unpublished test (needs at least one question).</summary>
    [HttpPost("{id:int}/Publish")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Publish(int id, CancellationToken ct)
    {
        await sender.Send(new PublishTheoryTestCommand { Id = id }, ct);
    }

    /// <summary>Hides a published test from candidates (409 if the test is not published).</summary>
    [HttpPost("{id:int}/Unpublish")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Unpublish(int id, CancellationToken ct)
    {
        await sender.Send(new UnpublishTheoryTestCommand { Id = id }, ct);
    }
}
