using Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.VideoLessons.Queries.List;
using Roadwise.Domain.Entities.TheoryTests;
using Roadwise.Shared.Constants;

namespace Roadwise.API.Controllers;

/// <summary>Video lessons (#48). Owner (Admin) only; candidates get their own view later (#52).</summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Admin)]
public class VideoLessonsController(ISender sender) : ControllerBase
{
    /// <summary>A bit above the video limit, the rest is the multipart envelope and the text fields.</summary>
    private const long MaxRequestBytes = VideoLessonEntity.Constraints.VideoMaxBytes + 1024 * 1024;

    [HttpGet]
    public async Task<PageResult<ListVideoLessonsQueryDto>> List([FromQuery] ListVideoLessonsQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    /// <summary>
    /// Uploads a lesson: multipart/form-data with the text fields and one field "file" (MP4 or WEBM, max 200 MB) → { id }.
    /// Both limits are needed: Kestrel allows 30 MB per request by default and the form reader 128 MB.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<object>> Create(
        [FromForm] string? title,
        [FromForm] string? description,
        [FromForm] int questionCategoryId,
        [FromForm] int durationSeconds,
        IFormFile? file,
        CancellationToken ct)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var id = await sender.Send(new CreateVideoLessonCommand
        {
            Title = title ?? string.Empty,
            Description = description,
            QuestionCategoryId = questionCategoryId,
            DurationSeconds = durationSeconds,
            Content = content,
            Length = file?.Length ?? 0
        }, ct);
        return Ok(new { id });
    }
}
