namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.DeleteImage;

/// <summary>Removes the image of a question (the file is deleted too). Only while the test is not published.</summary>
public sealed class DeleteQuestionImageCommand : IRequest<Unit>
{
    public int TheoryTestId { get; set; }
    public int Id { get; set; }
}
