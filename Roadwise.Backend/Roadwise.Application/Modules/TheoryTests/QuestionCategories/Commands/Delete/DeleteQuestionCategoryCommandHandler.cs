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

        // TODO (#32 questions): block deletion (409) while questions still use this category.

        // Soft delete (see DatabaseContext.ApplyAuditAndSoftDelete): the row stays, IsDeleted = true,
        // and the name becomes free again thanks to the filtered unique index.
        ctx.QuestionCategories.Remove(category);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
