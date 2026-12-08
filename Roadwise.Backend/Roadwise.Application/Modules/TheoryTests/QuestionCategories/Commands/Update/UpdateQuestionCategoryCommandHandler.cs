namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Update;

public sealed class UpdateQuestionCategoryCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateQuestionCategoryCommand, Unit>
{
    public async Task<Unit> Handle(UpdateQuestionCategoryCommand request, CancellationToken ct)
    {
        var category = await ctx.QuestionCategories
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (category is null)
            throw new RoadwiseNotFoundException($"Kategorija (ID={request.Id}) nije pronađena.");

        var name = request.Name.Trim();

        // Another category (not this one) must not already use the name.
        var exists = await ctx.QuestionCategories
            .AnyAsync(x => x.Id != request.Id && x.Name.ToLower() == name.ToLower(), ct);

        if (exists)
            throw new RoadwiseConflictException($"Kategorija \"{name}\" već postoji.");

        category.Name = name;
        category.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        // Existing questions keep their copied points; only new questions get the new value.
        category.Points = request.Points;
        category.IsEnabled = request.IsEnabled;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
