namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Delete;

public sealed class DeleteTheoryTestCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteTheoryTestCommand, Unit>
{
    public async Task<Unit> Handle(DeleteTheoryTestCommand request, CancellationToken ct)
    {
        var test = await ctx.TheoryTests
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (test is null)
            throw new RoadwiseNotFoundException($"Test (ID={request.Id}) nije pronađen.");

        // Allowed in every status. It is a soft delete (see DatabaseContext.ApplyAuditAndSoftDelete):
        // the row stays with IsDeleted = true, so it disappears from every list, but attempts that
        // point to it (#40) keep their history. A test is never stuck because of an unfinished attempt.
        ctx.TheoryTests.Remove(test);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
