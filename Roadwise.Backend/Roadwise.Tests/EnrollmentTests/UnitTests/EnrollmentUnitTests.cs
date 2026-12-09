using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Training.Enrollments.Commands.Create;
using Roadwise.Domain.Entities.Identity;
using Roadwise.Domain.Entities.Training;

namespace Roadwise.Tests.EnrollmentTests.UnitTests;

/// <summary>
/// Enrollment handler against an in-memory database with one candidate, one instructor and one package.
/// </summary>
public class EnrollmentUnitTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero));

    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, _time);
        context.Database.EnsureCreated(); // seeded categories (3 = B) and currencies (1 = BAM)

        context.Users.Add(new RoadwiseUserEntity { Id = 100, Firstname = "Amar", Lastname = "Kandidat", Email = "k@roadwise.local", IsCandidate = true });
        context.Users.Add(new RoadwiseUserEntity { Id = 101, Firstname = "Ina", Lastname = "Instruktor", Email = "i@roadwise.local", IsInstructor = true });
        context.TrainingPackages.Add(new TrainingPackageEntity { Id = 1, Name = "B standard", LicenseCategoryId = 3, CurrencyId = 1, Price = 1200m, DrivingLessons = 35, IsEnabled = true });
        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task Create_CandidateAndActivePackage_CopiesPriceAndDate()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateEnrollmentCommandHandler(context, _time);

        int id = await handler.Handle(new CreateEnrollmentCommand { CandidateId = 100, TrainingPackageId = 1 }, CancellationToken.None);

        var enrollment = await context.Enrollments.SingleAsync(x => x.Id == id);
        Assert.Equal(1200m, enrollment.Price);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, enrollment.EnrolledAtUtc);
    }

    [Fact]
    public async Task Create_SamePackageTwice_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateEnrollmentCommandHandler(context, _time);
        var command = new CreateEnrollmentCommand { CandidateId = 100, TrainingPackageId = 1 };
        await handler.Handle(command, CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Create_UserIsNotCandidate_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateEnrollmentCommandHandler(context, _time);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() =>
            handler.Handle(new CreateEnrollmentCommand { CandidateId = 101, TrainingPackageId = 1 }, CancellationToken.None));
    }
}
