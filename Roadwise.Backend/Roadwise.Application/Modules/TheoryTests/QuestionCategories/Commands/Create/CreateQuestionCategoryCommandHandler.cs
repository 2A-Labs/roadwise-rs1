using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Create;

public sealed class CreateQuestionCategoryCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateQuestionCategoryCommand, int>
{
    public async Task<int> Handle(CreateQuestionCategoryCommand request, CancellationToken ct)
    {
        var name = request.Name.Trim();

        // Case-insensitive duplicate check (also guarded by the unique index on Name).
        var exists = await ctx.QuestionCategories
            .AnyAsync(x => x.Name.ToLower() == name.ToLower(), ct);

        if (exists)
            throw new RoadwiseConflictException($"Kategorija \"{name}\" već postoji.");

        var category = new QuestionCategoryEntity
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Points = request.Points,
            IsEnabled = request.IsEnabled
        };

        ctx.QuestionCategories.Add(category);
        await ctx.SaveChangesAsync(ct);

        return category.Id;
    }
}
