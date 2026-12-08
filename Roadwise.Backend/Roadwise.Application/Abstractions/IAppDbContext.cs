using Roadwise.Domain.Entities.Finance;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Application.Abstractions;

// Application layer
public interface IAppDbContext
{
    DbSet<RoadwiseUserEntity> Users { get; }
    DbSet<RefreshTokenEntity> RefreshTokens { get; }
    DbSet<PasswordResetTokenEntity> PasswordResetTokens { get; }

    DbSet<CurrencyEntity> Currencies { get; }
    DbSet<ExchangeRateEntity> ExchangeRates { get; }
    DbSet<QuestionCategoryEntity> QuestionCategories { get; }
    DbSet<TheoryTestEntity> TheoryTests { get; }
    DbSet<QuestionEntity> Questions { get; }
    DbSet<AnswerEntity> Answers { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
