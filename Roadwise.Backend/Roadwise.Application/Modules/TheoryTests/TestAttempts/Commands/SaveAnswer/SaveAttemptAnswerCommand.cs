namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;

/// <summary>
/// Saves the candidate's answers to one question of an unfinished attempt.
/// AnswerIds is the whole selection for that question: it replaces what was saved before,
/// and an empty list clears the question.
/// </summary>
public sealed class SaveAttemptAnswerCommand : IRequest<Unit>
{
    public int TestAttemptId { get; set; }
    public int QuestionId { get; set; }
    public List<int> AnswerIds { get; set; } = [];
}
