using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Create;

public sealed class CreateTheoryTestCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateTheoryTestCommand, int>
{
    public async Task<int> Handle(CreateTheoryTestCommand request, CancellationToken ct)
    {
        var test = new TheoryTestEntity
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            PassPercentage = request.PassPercentage,
            TimeLimitMinutes = request.TimeLimitMinutes,
            Status = TheoryTestStatus.Draft // always Draft, the client cannot choose
        };

        ctx.TheoryTests.Add(test);
        await ctx.SaveChangesAsync(ct);

        return test.Id;
    }
}
