using Microsoft.Extensions.Logging;

namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Delete;

public sealed class DeleteVideoLessonCommandHandler(
    IAppDbContext ctx,
    IFileStorage fileStorage,
    ILogger<DeleteVideoLessonCommandHandler> logger)
    : IRequestHandler<DeleteVideoLessonCommand, Unit>
{
    public async Task<Unit> Handle(DeleteVideoLessonCommand request, CancellationToken ct)
    {
        var lesson = await ctx.VideoLessons
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (lesson is null)
            throw new RoadwiseNotFoundException($"Lekcija (ID={request.Id}) nije pronađena.");

        // Soft delete (see DatabaseContext.ApplyAuditAndSoftDelete): the row stays with IsDeleted = true.
        ctx.VideoLessons.Remove(lesson);
        await ctx.SaveChangesAsync(ct);

        // The file is really deleted: it can have 200 MB and nothing shows it anymore.
        await VideoLessonFiles.DeleteUnusedAsync(fileStorage, lesson.VideoPath, logger);

        return Unit.Value;
    }
}
