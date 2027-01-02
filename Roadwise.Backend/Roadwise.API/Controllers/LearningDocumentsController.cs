using Roadwise.Application.Modules.TheoryTests.LearningDocuments.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.LearningDocuments.Queries.List;
using Roadwise.Domain.Entities.TheoryTests;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>PDF documents for learning (#50). Owner (Admin) only; candidates get their own view later (#53).</summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Admin)]
public class LearningDocumentsController(ISender sender) : ControllerBase
{
    /// <summary>A bit above the file limit, the rest is the multipart envelope and the text fields.</summary>
    private const long MaxRequestBytes = LearningDocumentEntity.Constraints.FileMaxBytes + 1024 * 1024;

    [HttpGet]
    public async Task<PageResult<ListLearningDocumentsQueryDto>> List([FromQuery] ListLearningDocumentsQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    /// <summary>Uploads a document: multipart/form-data with the text fields and one field "file" (PDF, max 20 MB) → { id }.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<ActionResult<object>> Create(
        [FromForm] string? title,
        [FromForm] string? description,
        [FromForm] int questionCategoryId,
        IFormFile? file,
        CancellationToken ct)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var id = await sender.Send(new CreateLearningDocumentCommand
        {
            Title = title ?? string.Empty,
            Description = description,
            QuestionCategoryId = questionCategoryId,
            Content = content,
            Length = file?.Length ?? 0
        }, ct);
        return Ok(new { id });
    }
}
