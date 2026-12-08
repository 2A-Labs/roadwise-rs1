using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.DeleteImage;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.UploadImage;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.Update;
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

    [HttpPut("{id:int}")]
    public async Task Update(int testId, int id, UpdateQuestionCommand command, CancellationToken ct)
    {
        // Ids from the route win over anything in the body.
        command.TheoryTestId = testId;
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }

    [HttpDelete("{id:int}")]
    public async Task Delete(int testId, int id, CancellationToken ct)
    {
        await sender.Send(new DeleteQuestionCommand { TheoryTestId = testId, Id = id }, ct);
    }

    /// <summary>
    /// Uploads (or replaces) the question image: multipart/form-data with one field "file" (JPG, PNG or WEBP, max 2 MB).
    /// Returns the relative URL of the image, served by the static files middleware.
    /// </summary>
    [HttpPut("{id:int}/Image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(3 * 1024 * 1024)] // a bit above the 2 MB image limit, the rest is the multipart envelope
    public async Task<ActionResult<object>> UploadImage(int testId, int id, IFormFile? file, CancellationToken ct)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var imageUrl = await sender.Send(new UploadQuestionImageCommand
        {
            TheoryTestId = testId,
            Id = id,
            Content = content,
            Length = file?.Length ?? 0
        }, ct);
        return Ok(new { imageUrl });
    }

    [HttpDelete("{id:int}/Image")]
    public async Task DeleteImage(int testId, int id, CancellationToken ct)
    {
        await sender.Send(new DeleteQuestionImageCommand { TheoryTestId = testId, Id = id }, ct);
    }
}
