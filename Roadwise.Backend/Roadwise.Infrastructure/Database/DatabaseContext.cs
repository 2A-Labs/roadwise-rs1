using Roadwise.Application.Abstractions;
using Roadwise.Domain.Entities.Finance;
using Roadwise.Domain.Entities.TheoryTests;
using Roadwise.Domain.Entities.Training;

namespace Roadwise.Infrastructure.Database;

public partial class DatabaseContext : DbContext, IAppDbContext
{
    public DbSet<RoadwiseUserEntity> Users => Set<RoadwiseUserEntity>();
    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    public DbSet<PasswordResetTokenEntity> PasswordResetTokens => Set<PasswordResetTokenEntity>();

    public DbSet<CurrencyEntity> Currencies => Set<CurrencyEntity>();
    public DbSet<ExchangeRateEntity> ExchangeRates => Set<ExchangeRateEntity>();
    public DbSet<QuestionCategoryEntity> QuestionCategories => Set<QuestionCategoryEntity>();
    public DbSet<LicenseCategoryEntity> LicenseCategories => Set<LicenseCategoryEntity>();
    public DbSet<TrainingPackageEntity> TrainingPackages => Set<TrainingPackageEntity>();
    public DbSet<EnrollmentEntity> Enrollments => Set<EnrollmentEntity>();
    public DbSet<TheoryTestEntity> TheoryTests => Set<TheoryTestEntity>();
    public DbSet<QuestionEntity> Questions => Set<QuestionEntity>();
    public DbSet<AnswerEntity> Answers => Set<AnswerEntity>();
    public DbSet<TestAttemptEntity> TestAttempts => Set<TestAttemptEntity>();
    public DbSet<TestAttemptAnswerEntity> TestAttemptAnswers => Set<TestAttemptAnswerEntity>();
    public DbSet<TestAttemptQuestionResultEntity> TestAttemptQuestionResults => Set<TestAttemptQuestionResultEntity>();
    public DbSet<VideoLessonEntity> VideoLessons => Set<VideoLessonEntity>();
    public DbSet<LearningDocumentEntity> LearningDocuments => Set<LearningDocumentEntity>();

    private readonly TimeProvider _clock;
    public DatabaseContext(DbContextOptions<DatabaseContext> options, TimeProvider clock) : base(options)
    {
        _clock = clock;
    }
}
