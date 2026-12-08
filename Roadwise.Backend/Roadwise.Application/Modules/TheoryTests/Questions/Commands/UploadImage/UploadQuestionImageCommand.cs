namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.UploadImage;

/// <summary>
/// Sets or replaces the image of a question. Only the owner (Admin), and only while the test is not published.
/// The controller turns the uploaded IFormFile into a stream, so this layer does not depend on ASP.NET.
/// </summary>
public sealed class UploadQuestionImageCommand : IRequest<string>
{
    public int TheoryTestId { get; set; }
    public int Id { get; set; }

    /// <summary>Content of the uploaded file.</summary>
    public Stream Content { get; set; } = Stream.Null;

    /// <summary>Size in bytes as reported by the upload (checked again while reading).</summary>
    public long Length { get; set; }
}
