using Roadwise.Application.Modules.Training.LicenseCategories.Commands.Create;
using Roadwise.Application.Modules.Training.LicenseCategories.Commands.Delete;
using Roadwise.Application.Modules.Training.LicenseCategories.Commands.Update;
using Roadwise.Application.Modules.Training.LicenseCategories.Queries.GetById;
using Roadwise.Application.Modules.Training.LicenseCategories.Queries.List;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// License categories codebook (AM, A, B, C, D...).
/// Any signed-in user can read; only the owner (Admin) can change.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize]
public class LicenseCategoriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<ListLicenseCategoriesQueryDto>> List([FromQuery] ListLicenseCategoriesQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpGet("{id:int}")]
    public async Task<GetLicenseCategoryByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetLicenseCategoryByIdQuery { Id = id }, ct);
        return result;
    }

    [HttpPost]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<ActionResult<int>> Create(CreateLicenseCategoryCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Update(int id, UpdateLicenseCategoryCommand command, CancellationToken ct)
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
        await sender.Send(new DeleteLicenseCategoryCommand { Id = id }, ct);
    }
}
