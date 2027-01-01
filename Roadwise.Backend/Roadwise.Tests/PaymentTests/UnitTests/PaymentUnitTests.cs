using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Finance.Payments.Commands.Create;
using Roadwise.Domain.Entities.Identity;
using Roadwise.Domain.Entities.Training;

namespace Roadwise.Tests.PaymentTests.UnitTests;

/// <summary>
/// Payment handler against an in-memory database with one candidate enrolled in two packages:
/// enrollment 1 costs 1200 KM, enrollment 2 is priced in another currency.
/// </summary>
public class PaymentUnitTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));

    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, _time);
        context.Database.EnsureCreated(); // seeded categories (3 = B) and currencies (1 = BAM)

        context.Users.Add(new RoadwiseUserEntity { Id = 100, Firstname = "Amar", Lastname = "Kandidat", Email = "k@roadwise.local", IsCandidate = true });
        context.TrainingPackages.Add(new TrainingPackageEntity { Id = 1, Name = "B standard", LicenseCategoryId = 3, CurrencyId = 1, Price = 1200m, DrivingLessons = 35, IsEnabled = true });
        context.TrainingPackages.Add(new TrainingPackageEntity { Id = 2, Name = "B strana valuta", LicenseCategoryId = 3, CurrencyId = 2, Price = 600m, DrivingLessons = 35, IsEnabled = true });
        context.Enrollments.Add(new EnrollmentEntity { Id = 1, CandidateId = 100, TrainingPackageId = 1, Price = 1200m });
        context.Enrollments.Add(new EnrollmentEntity { Id = 2, CandidateId = 100, TrainingPackageId = 2, Price = 600m });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task Create_ValidAmount_SavesAmountAndDate()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreatePaymentCommandHandler(context, _time);

        int id = await handler.Handle(new CreatePaymentCommand { EnrollmentId = 1, Amount = 300m }, CancellationToken.None);

        var payment = await context.Payments.SingleAsync(x => x.Id == id);
        Assert.Equal(300m, payment.Amount);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, payment.PaidAtUtc);
    }

    [Fact]
    public async Task Create_MoreThanLeftToPay_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreatePaymentCommandHandler(context, _time);
        await handler.Handle(new CreatePaymentCommand { EnrollmentId = 1, Amount = 1000m }, CancellationToken.None);

        // 200 KM is left: 200.01 is too much, exactly 200 is fine.
        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            handler.Handle(new CreatePaymentCommand { EnrollmentId = 1, Amount = 200.01m }, CancellationToken.None));

        await handler.Handle(new CreatePaymentCommand { EnrollmentId = 1, Amount = 200m }, CancellationToken.None);
        Assert.Equal(1200m, await context.Payments.SumAsync(x => x.Amount));
    }

    [Fact]
    public async Task Create_PackageNotInKm_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreatePaymentCommandHandler(context, _time);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            handler.Handle(new CreatePaymentCommand { EnrollmentId = 2, Amount = 100m }, CancellationToken.None));
    }

    [Fact]
    public async Task Create_UnknownEnrollment_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreatePaymentCommandHandler(context, _time);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() =>
            handler.Handle(new CreatePaymentCommand { EnrollmentId = 99, Amount = 100m }, CancellationToken.None));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-50, false)]
    [InlineData(10.555, false)]
    [InlineData(10.55, true)]
    public void Validator_ChecksAmount(double amount, bool isValid)
    {
        var command = new CreatePaymentCommand { EnrollmentId = 1, Amount = (decimal)amount };

        var result = new CreatePaymentCommandValidator().Validate(command);

        Assert.Equal(isValid, result.IsValid);
    }
}
