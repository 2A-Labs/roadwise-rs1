namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.Delete;

public sealed class DeleteTheoryTestCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
