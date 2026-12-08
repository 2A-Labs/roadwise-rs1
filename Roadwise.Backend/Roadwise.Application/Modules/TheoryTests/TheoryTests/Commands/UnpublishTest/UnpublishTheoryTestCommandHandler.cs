using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.UnpublishTest;

public sealed class UnpublishTheoryTestCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UnpublishTheoryTestCommand, Unit>
{
    public async Task<Unit> Handle(UnpublishTheoryTestCommand request, CancellationToken ct)
    {
        var test = await ctx.TheoryTests
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (test is null)
            throw new RoadwiseNotFoundException($"Test (ID={request.Id}) nije pronađen.");

        // A draft was never visible to candidates and an unpublished test is already hidden.
        if (test.Status != TheoryTestStatus.Published)
            throw new RoadwiseConflictException("Test nije objavljen, pa se ne može povući.");

        test.Status = TheoryTestStatus.Unpublished;
        // PublishedAtUtc stays as the time of the last publication.

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
