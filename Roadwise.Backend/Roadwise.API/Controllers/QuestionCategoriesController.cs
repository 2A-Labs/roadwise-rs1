using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Update;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.GetById;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Queries.List;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Question categories codebook (Teorija, Raskrsnice, Saobraćajni znakovi, Prva pomoć...).
/// Any signed-in user can read; only the owner (Admin) can change.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize]
public class QuestionCategoriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<ListQuestionCategoriesQueryDto>> List([FromQuery] ListQuestionCategoriesQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpGet("{id:int}")]
    public async Task<GetQuestionCategoryByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetQuestionCategoryByIdQuery { Id = id }, ct);
        return result;
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<ActionResult<int>> Create(CreateQuestionCategoryCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Update(int id, UpdateQuestionCategoryCommand command, CancellationToken ct)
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
        await sender.Send(new DeleteQuestionCategoryCommand { Id = id }, ct);
    }
}
