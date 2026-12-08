namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Delete;

/// <summary>Deletes a question with its answers (soft delete). Only while the test is not published.</summary>
public sealed class DeleteQuestionCommand : IRequest<Unit>
{
    public int TheoryTestId { get; set; }
    public int Id { get; set; }
}
