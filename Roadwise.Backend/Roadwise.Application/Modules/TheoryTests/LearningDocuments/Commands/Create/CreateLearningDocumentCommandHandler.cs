using FluentValidation.Results;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.LearningDocuments.Commands.Create;

public sealed class CreateLearningDocumentCommandHandler(IAppDbContext ctx, IFileStorage fileStorage)
    : IRequestHandler<CreateLearningDocumentCommand, int>
{
    /// <summary>Sub-folder of wwwroot/uploads for documents.</summary>
    public const string Folder = "documents";

    /// <summary>Every PDF file starts with these bytes. The file name and Content-Type come from the client, so they are not trusted.</summary>
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    public async Task<int> Handle(CreateLearningDocumentCommand request, CancellationToken ct)
    {
        var category = await ctx.QuestionCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.QuestionCategoryId, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.QuestionCategoryId}) nije pronađena.");

        if (!category.IsEnabled)
            throw new RoadwiseConflictException("Kategorija je onemogućena i ne može se koristiti za nove dokumente.");

        var header = new byte[PdfSignature.Length];
        await request.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        if (!header.SequenceEqual(PdfSignature))
            throw new ValidationException([new ValidationFailure("file", "Dozvoljeni su samo PDF dokumenti.")]);

        request.Content.Position = 0; // back to the start, otherwise the saved file would miss its first bytes
        var filePath = await fileStorage.SaveAsync(request.Content, Folder, ".pdf", ct);

        var document = new LearningDocumentEntity
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            QuestionCategoryId = request.QuestionCategoryId,
            FilePath = filePath,
            SizeBytes = request.Length
        };

        try
        {
            ctx.LearningDocuments.Add(document);
            await ctx.SaveChangesAsync(ct);
        }
        catch
        {
            // The document was not saved, so nothing would ever use the file: remove it.
            await fileStorage.DeleteAsync(filePath, CancellationToken.None);
            throw;
        }

        return document.Id;
    }
}
