using Microsoft.Extensions.Logging;

namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Update;

public sealed class UpdateVideoLessonCommandHandler(
    IAppDbContext ctx,
    IFileStorage fileStorage,
    ILogger<UpdateVideoLessonCommandHandler> logger)
    : IRequestHandler<UpdateVideoLessonCommand, Unit>
{
    public async Task<Unit> Handle(UpdateVideoLessonCommand request, CancellationToken ct)
    {
        var lesson = await ctx.VideoLessons
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (lesson is null)
            throw new RoadwiseNotFoundException($"Lekcija (ID={request.Id}) nije pronađena.");

        var category = await ctx.QuestionCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.QuestionCategoryId, ct);
        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.QuestionCategoryId}) nije pronađena.");

        // Moving to a disabled category is not allowed, but keeping the current one is (same rule as for questions, #35).
        if (!category.IsEnabled && category.Id != lesson.QuestionCategoryId)
            throw new RoadwiseConflictException("Kategorija je onemogućena i ne može se koristiti za lekcije.");

        lesson.Title = request.Title.Trim();
        lesson.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        lesson.QuestionCategoryId = request.QuestionCategoryId;

        if (!request.HasNewVideo)
        {
            await ctx.SaveChangesAsync(ct);
            return Unit.Value;
        }

        // The new file is saved first and the old one deleted last,
        // so the lesson always points to a file that exists, whatever fails in between.
        var oldPath = lesson.VideoPath;
        var newPath = await VideoLessonFiles.SaveAsync(fileStorage, request.Content, ct);
        lesson.VideoPath = newPath;
        lesson.DurationSeconds = request.DurationSeconds;

        try
        {
            await ctx.SaveChangesAsync(ct);
        }
        catch
        {
            await VideoLessonFiles.DeleteUnusedAsync(fileStorage, newPath, logger);
            throw;
        }

        await VideoLessonFiles.DeleteUnusedAsync(fileStorage, oldPath, logger);

        return Unit.Value;
    }
}
