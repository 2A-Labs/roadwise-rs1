using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Create;

public sealed class CreateVideoLessonCommandHandler(IAppDbContext ctx, IFileStorage fileStorage)
    : IRequestHandler<CreateVideoLessonCommand, int>
{
    public async Task<int> Handle(CreateVideoLessonCommand request, CancellationToken ct)
    {
        var category = await ctx.QuestionCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.QuestionCategoryId, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.QuestionCategoryId}) nije pronađena.");

        if (!category.IsEnabled)
            throw new RoadwiseConflictException("Kategorija je onemogućena i ne može se koristiti za nove lekcije.");

        var videoPath = await VideoLessonFiles.SaveAsync(fileStorage, request.Content, ct);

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
