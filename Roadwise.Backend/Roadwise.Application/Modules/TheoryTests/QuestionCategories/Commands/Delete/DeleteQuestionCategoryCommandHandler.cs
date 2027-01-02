namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Delete;

public sealed class DeleteQuestionCategoryCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteQuestionCategoryCommand, Unit>
{
    public async Task<Unit> Handle(DeleteQuestionCategoryCommand request, CancellationToken ct)
    {
        var category = await ctx.QuestionCategories
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.Id}) nije pronađena.");

        // Questions keep pointing to their category, so a category in use cannot be deleted.
        // Questions of a deleted test do not count: that test is gone for everyone.
        var isInUse = await ctx.Questions
            .AnyAsync(x => x.QuestionCategoryId == request.Id && !x.TheoryTest!.IsDeleted, ct);

        if (isInUse)
            throw new RoadwiseConflictException("Kategorija se koristi u pitanjima i ne može se obrisati. Možete je onemogućiti.");

        // Video lessons use the same categories (#48).
        var hasLessons = await ctx.VideoLessons.AnyAsync(x => x.QuestionCategoryId == request.Id, ct);
        if (hasLessons)
            throw new RoadwiseConflictException("Kategorija se koristi u video lekcijama i ne može se obrisati. Možete je onemogućiti.");

        // Documents too (#50).
        var hasDocuments = await ctx.LearningDocuments.AnyAsync(x => x.QuestionCategoryId == request.Id, ct);
        if (hasDocuments)
            throw new RoadwiseConflictException("Kategorija se koristi u dokumentima i ne može se obrisati. Možete je onemogućiti.");

        // Soft delete (see DatabaseContext.ApplyAuditAndSoftDelete): the row stays, IsDeleted = true,
        // and the name becomes free again thanks to the filtered unique index.
        ctx.QuestionCategories.Remove(category);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
