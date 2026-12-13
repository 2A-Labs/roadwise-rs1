namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.Submit;

/// <summary>
/// The candidate hands in an unfinished attempt. Unanswered questions are allowed
/// (the time limit in #43 submits whatever is answered). After this the answers cannot be changed.
/// </summary>
public sealed class SubmitTestAttemptCommand : IRequest<Unit>
{
    public int Id { get; set; }
}
