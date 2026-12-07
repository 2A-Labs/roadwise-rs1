namespace Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Delete;

public sealed class DeleteQuestionCategoryCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
