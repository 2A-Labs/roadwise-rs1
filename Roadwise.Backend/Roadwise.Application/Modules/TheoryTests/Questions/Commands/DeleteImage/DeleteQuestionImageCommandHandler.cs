using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.DeleteImage;

public sealed class DeleteQuestionImageCommandHandler(IAppDbContext ctx, IFileStorage fileStorage)
    : IRequestHandler<DeleteQuestionImageCommand, Unit>
{
    public async Task<Unit> Handle(DeleteQuestionImageCommand request, CancellationToken ct)
    {
        var question = await ctx.Questions
            .Include(x => x.TheoryTest)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TheoryTestId == request.TheoryTestId, ct);

        if (question is null)
            throw new RoadwiseNotFoundException($"Pitanje (ID={request.Id}) nije pronađeno u ovom testu.");

        if (question.TheoryTest!.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Pitanja objavljenog testa se ne mogu mijenjati. Prvo ga povucite.");

        // Nothing to remove: the result is the same as after a successful removal.
        if (question.ImagePath is null)
            return Unit.Value;

        var oldPath = question.ImagePath;
        question.ImagePath = null;
        await ctx.SaveChangesAsync(ct);

        // The file goes only after the database no longer points to it.
        await fileStorage.DeleteAsync(oldPath, CancellationToken.None);

        return Unit.Value;
    }
}
