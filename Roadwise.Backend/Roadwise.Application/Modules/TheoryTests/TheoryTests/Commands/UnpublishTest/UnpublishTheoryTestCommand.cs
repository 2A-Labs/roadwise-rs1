namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.UnpublishTest;

/// <summary>
/// Hides a published theory test from candidates. Only the owner (Admin).
/// Only a published test can be unpublished; afterwards it can be edited and published again.
/// </summary>
public sealed class UnpublishTheoryTestCommand : IRequest<Unit>
{
    public int Id { get; set; }
}
