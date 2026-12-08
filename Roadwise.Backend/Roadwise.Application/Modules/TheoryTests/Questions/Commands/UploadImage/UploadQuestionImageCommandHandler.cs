using FluentValidation.Results;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.UploadImage;

public sealed class UploadQuestionImageCommandHandler(IAppDbContext ctx, IFileStorage fileStorage)
    : IRequestHandler<UploadQuestionImageCommand, string>
{
    /// <summary>Sub-folder of wwwroot/uploads for question images.</summary>
    public const string Folder = "questions";

    public async Task<string> Handle(UploadQuestionImageCommand request, CancellationToken ct)
    {
        var question = await ctx.Questions
            .Include(x => x.TheoryTest)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TheoryTestId == request.TheoryTestId, ct);

        if (question is null)
            throw new RoadwiseNotFoundException($"Pitanje (ID={request.Id}) nije pronađeno u ovom testu.");

        // Same rule as editing the question (#35).
        if (question.TheoryTest!.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Pitanja objavljenog testa se ne mogu mijenjati. Prvo ga povucite.");

        // Read at most one byte over the limit, so a client that lies about the size cannot fill the memory.
        using var buffer = new MemoryStream();
        await CopyAtMostAsync(request.Content, buffer, QuestionEntity.Constraints.ImageMaxBytes + 1, ct);

        if (buffer.Length > QuestionEntity.Constraints.ImageMaxBytes)
            throw InvalidFile($"Slika može imati najviše {QuestionEntity.Constraints.ImageMaxBytes / (1024 * 1024)} MB.");

        // The file name and Content-Type come from the client; only the first bytes tell the real type.
        var contentType = ImageFileSignature.DetectContentType(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (contentType is null)
            throw InvalidFile("Dozvoljene su samo slike JPG, PNG i WEBP.");

        buffer.Position = 0;
        var newPath = await fileStorage.SaveAsync(buffer, Folder, ImageFileSignature.GetFileExtension(contentType), ct);

        var oldPath = question.ImagePath;
        question.ImagePath = newPath;

        try
        {
            await ctx.SaveChangesAsync(ct);
        }
        catch
        {
            // The database was not changed, so the new file would never be used: remove it.
            await fileStorage.DeleteAsync(newPath, CancellationToken.None);
            throw;
        }

        // The old file is deleted only after the database points to the new one.
        if (oldPath is not null)
            await fileStorage.DeleteAsync(oldPath, CancellationToken.None);

        return newPath;
    }

    private static ValidationException InvalidFile(string message) =>
        new([new ValidationFailure("file", message)]);

    private static async Task CopyAtMostAsync(Stream source, Stream target, long maxBytes, CancellationToken ct)
    {
        var chunk = new byte[81920];
        long total = 0;
        int read;
        while (total < maxBytes && (read = await source.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, maxBytes - total)), ct)) > 0)
        {
            await target.WriteAsync(chunk.AsMemory(0, read), ct);
            total += read;
        }
    }
}
