using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Modules.TheoryTests.Questions.Commands.Create;

public sealed class CreateQuestionCommandValidator : AbstractValidator<CreateQuestionCommand>
{
    public CreateQuestionCommandValidator()
    {
        // Only the shape of the data; the test and category are checked by the handler (404 / 409).
        RuleFor(x => x.QuestionCategoryId)
            .GreaterThan(0).WithMessage("Kategorija je obavezna.");

        RuleFor(x => x.Text)
            .Cascade(CascadeMode.Stop)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Tekst pitanja je obavezan.")
            .Must(t => t.Trim().Length <= QuestionEntity.Constraints.TextMaxLength)
                .WithMessage($"Tekst pitanja može imati najviše {QuestionEntity.Constraints.TextMaxLength} znakova.");

        RuleFor(x => x.Answers)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Odgovori su obavezni.")
            .Must(a => a.Count >= QuestionEntity.Constraints.AnswersMin && a.Count <= QuestionEntity.Constraints.AnswersMax)
                .WithMessage($"Pitanje mora imati između {QuestionEntity.Constraints.AnswersMin} i {QuestionEntity.Constraints.AnswersMax} odgovora.")
            .Must(a => a.Any(x => x.IsCorrect))
                .WithMessage("Bar jedan odgovor mora biti tačan.");

        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(a => a.Text)
                .Cascade(CascadeMode.Stop)
                .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Tekst odgovora je obavezan.")
                .Must(t => t.Trim().Length <= AnswerEntity.Constraints.TextMaxLength)
                    .WithMessage($"Tekst odgovora može imati najviše {AnswerEntity.Constraints.TextMaxLength} znakova.");
        });
    }
}
