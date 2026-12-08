namespace Roadwise.Application.Modules.TheoryTests.TheoryTests.Commands.PublishTest;

/// <summary>
/// Publishes a theory test, so candidates can see and take it. Only the owner (Admin).
/// A draft or an unpublished test can be published; it needs at least one question.
/// </summary>
public sealed class PublishTheoryTestCommand : IRequest<Unit>
{
    public int Id { get; set; }
}
