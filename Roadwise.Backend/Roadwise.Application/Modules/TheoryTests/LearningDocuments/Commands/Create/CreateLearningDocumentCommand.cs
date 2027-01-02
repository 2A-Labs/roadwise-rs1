namespace Roadwise.Application.Modules.TheoryTests.LearningDocuments.Commands.Create;

/// <summary>
/// Uploads a new PDF document (#50). Only the owner (Admin).
/// The controller turns the uploaded IFormFile into a stream, so this layer does not depend on ASP.NET.
/// </summary>
public sealed class CreateLearningDocumentCommand : IRequest<int>
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int QuestionCategoryId { get; set; }

    /// <summary>Content of the uploaded file.</summary>
    public Stream Content { get; set; } = Stream.Null;

    /// <summary>Size in bytes, measured by the server while receiving the file.</summary>
    public long Length { get; set; }
}
