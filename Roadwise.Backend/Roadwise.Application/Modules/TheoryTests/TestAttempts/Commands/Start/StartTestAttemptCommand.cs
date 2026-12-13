namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Start;

/// <summary>
/// A candidate starts a published theory test. Returns the id of the new attempt.
/// A candidate has at most one unfinished attempt: starting a test closes (abandons) any other unfinished one.
/// </summary>
public sealed class StartTestAttemptCommand : IRequest<int>
{
    public int TheoryTestId { get; set; }
}
