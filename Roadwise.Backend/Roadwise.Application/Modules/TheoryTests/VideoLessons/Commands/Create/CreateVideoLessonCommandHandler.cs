using FluentValidation.Results;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Create;

public sealed class CreateVideoLessonCommandHandler(IAppDbContext ctx, IFileStorage fileStorage)
    : IRequestHandler<CreateVideoLessonCommand, int>
{
    /// <summary>Sub-folder of wwwroot/uploads for video lessons.</summary>
    public const string Folder = "videos";

    public async Task<int> Handle(CreateVideoLessonCommand request, CancellationToken ct)
    {
        var category = await ctx.QuestionCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.QuestionCategoryId, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.QuestionCategoryId}) nije pronađena.");

        if (!category.IsEnabled)
            throw new RoadwiseConflictException("Kategorija je onemogućena i ne može se koristiti za nove lekcije.");

        // Only the first bytes are read here to find the real type. A video can have 200 MB,
        // so it is never loaded into memory as a whole: SaveAsync copies the stream to disk in small parts.
        var header = new byte[VideoFileSignature.HeaderLength];
        var read = await request.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        var extension = VideoFileSignature.DetectExtension(header.AsSpan(0, read));
        if (extension is null)
            throw new ValidationException([new ValidationFailure("file", "Dozvoljeni su samo MP4 i WEBM video fajlovi.")]);

        request.Content.Position = 0; // back to the start, otherwise the saved file would miss its header
        var videoPath = await fileStorage.SaveAsync(request.Content, Folder, extension, ct);

        var lesson = new VideoLessonEntity
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            QuestionCategoryId = request.QuestionCategoryId,
            VideoPath = videoPath,
            DurationSeconds = request.DurationSeconds
        };

        try
        {
            ctx.VideoLessons.Add(lesson);
            await ctx.SaveChangesAsync(ct);
        }
        catch
        {
            // The lesson was not saved, so nothing would ever use the file: remove it.
            await fileStorage.DeleteAsync(videoPath, CancellationToken.None);
            throw;
        }

        return lesson.Id;
    }
}
