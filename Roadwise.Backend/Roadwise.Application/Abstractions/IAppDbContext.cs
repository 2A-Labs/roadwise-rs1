using Roadwise.Domain.Entities.Finance;
using Roadwise.Domain.Entities.TheoryTests;
using Roadwise.Domain.Entities.Training;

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
    DbSet<LicenseCategoryEntity> LicenseCategories { get; }
    DbSet<TrainingPackageEntity> TrainingPackages { get; }
    DbSet<EnrollmentEntity> Enrollments { get; }
    DbSet<TheoryTestEntity> TheoryTests { get; }
    DbSet<QuestionEntity> Questions { get; }
    DbSet<AnswerEntity> Answers { get; }
    DbSet<TestAttemptEntity> TestAttempts { get; }
    DbSet<TestAttemptAnswerEntity> TestAttemptAnswers { get; }
    DbSet<TestAttemptQuestionResultEntity> TestAttemptQuestionResults { get; }
    DbSet<VideoLessonEntity> VideoLessons { get; }
    DbSet<LearningDocumentEntity> LearningDocuments { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
