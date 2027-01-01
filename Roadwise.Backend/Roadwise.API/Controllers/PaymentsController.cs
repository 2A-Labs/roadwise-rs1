using Roadwise.Application.Modules.Finance.Payments.Commands.Create;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>
/// Payments of candidates. Only instructors can record them.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Instructor)]
public class PaymentsController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<int>> Create(CreatePaymentCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }
}
