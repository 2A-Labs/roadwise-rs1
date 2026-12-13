using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.TestAttempts.Commands.SaveAnswer;

public sealed class SaveAttemptAnswerCommandValidator : AbstractValidator<SaveAttemptAnswerCommand>
{
    public SaveAttemptAnswerCommandValidator()
    {
        RuleFor(x => x.AnswerIds)
            .NotNull().WithMessage("Lista odgovora je obavezna.")
            .Must(ids => ids.Count <= QuestionEntity.Constraints.AnswersMax)
                .WithMessage($"Pitanje ima najviše {QuestionEntity.Constraints.AnswersMax} odgovora.")
            .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("Isti odgovor je poslan više puta.");
    }
}
