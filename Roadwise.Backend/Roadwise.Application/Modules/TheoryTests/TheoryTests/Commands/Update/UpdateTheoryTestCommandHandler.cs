using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Update;

public sealed class UpdateTheoryTestCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateTheoryTestCommand, Unit>
{
    public async Task<Unit> Handle(UpdateTheoryTestCommand request, CancellationToken ct)
    {
        var test = await ctx.TheoryTests
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (test is null)
            throw new RoadwiseNotFoundException($"Test (ID={request.Id}) nije pronađen.");

        // Candidates may be taking a published test right now, so its rules must not change under them.
        // The owner unpublishes it first (#38), then edits it.
        if (test.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Objavljen test se ne može mijenjati. Prvo ga povucite.");

        test.Title = request.Title.Trim();
        test.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        test.PassPercentage = request.PassPercentage;
        test.TimeLimitMinutes = request.TimeLimitMinutes;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
