using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.PublishTest;

public sealed class PublishTheoryTestCommandHandler(IAppDbContext ctx, TimeProvider timeProvider)
    : IRequestHandler<PublishTheoryTestCommand, Unit>
{
    public async Task<Unit> Handle(PublishTheoryTestCommand request, CancellationToken ct)
    {
        var test = await ctx.TheoryTests
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (test is null)
            throw new RoadwiseNotFoundException($"Test (ID={request.Id}) nije pronađen.");

        if (test.Status == TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Test je već objavljen.");

        // A candidate must never start an empty test. Questions themselves are always valid
        // (2–4 answers, at least one correct), because create and edit already check that.
        var hasQuestions = await ctx.Questions.AnyAsync(x => x.TheoryTestId == request.Id, ct);
        if (!hasQuestions)
            throw new RoadwiseConflictException("Test bez pitanja se ne može objaviti. Prvo dodajte pitanja.");

        test.Status = TheoryTestStatus.Published;
        // TimeProvider instead of DateTime.UtcNow, so unit tests can control the time.
        test.PublishedAtUtc = timeProvider.GetUtcNow().UtcDateTime;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
