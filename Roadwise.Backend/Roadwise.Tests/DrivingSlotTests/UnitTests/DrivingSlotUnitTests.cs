using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Training.DrivingSlots.Commands.Create;
using Roadwise.Application.Modules.Training.DrivingSlots.Queries.ListMine;
using Roadwise.Domain.Entities.Training;

namespace Roadwise.Tests.DrivingSlotTests.UnitTests;

/// <summary>
/// Driving slot handlers against an in-memory database. "Now" is 22.12.2026. 10:00 UTC.
/// </summary>
public class DrivingSlotUnitTests
{
    private sealed class FakeCurrentUser(int userId, bool isInstructor) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
        public bool IsInstructor => isInstructor;
        public bool IsCandidate => !isInstructor;
    }

    private static readonly FakeCurrentUser Instructor = new(100, isInstructor: true);
    private static readonly FakeCurrentUser Candidate = new(200, isInstructor: false);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));

    private DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        return new DatabaseContext(options, _time);
    }

    private static DateTime Utc(int day, int hour) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Create_FutureSlot_BelongsToSignedInInstructor()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateDrivingSlotCommandHandler(context, Instructor, _time);

        int id = await handler.Handle(new CreateDrivingSlotCommand { StartsAtUtc = Utc(23, 8), EndsAtUtc = Utc(23, 9) }, CancellationToken.None);

        var slot = await context.DrivingSlots.SingleAsync(x => x.Id == id);
        Assert.Equal(100, slot.InstructorId);
        Assert.Equal(Utc(23, 8), slot.StartsAtUtc);
        Assert.Equal(Utc(23, 9), slot.EndsAtUtc);
    }

    [Fact]
    public async Task Create_SlotInThePast_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateDrivingSlotCommandHandler(context, Instructor, _time);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() =>
            handler.Handle(new CreateDrivingSlotCommand { StartsAtUtc = Utc(22, 9), EndsAtUtc = Utc(22, 11) }, CancellationToken.None));
    }

    [Fact]
    public async Task Create_ByCandidate_ThrowsForbidden()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateDrivingSlotCommandHandler(context, Candidate, _time);

        await Assert.ThrowsAsync<RoadwiseForbiddenException>(() =>
            handler.Handle(new CreateDrivingSlotCommand { StartsAtUtc = Utc(23, 8), EndsAtUtc = Utc(23, 9) }, CancellationToken.None));
    }

    [Fact]
    public async Task ListMine_ReturnsOnlyOwnSlotsOfThatDay_OrderedByStart()
    {
        using var context = GetInMemoryDbContext();
        context.DrivingSlots.AddRange(
            new DrivingSlotEntity { Id = 1, InstructorId = 100, StartsAtUtc = Utc(23, 12), EndsAtUtc = Utc(23, 13) },
            new DrivingSlotEntity { Id = 2, InstructorId = 100, StartsAtUtc = Utc(23, 0), EndsAtUtc = Utc(23, 1) },
            new DrivingSlotEntity { Id = 3, InstructorId = 100, StartsAtUtc = Utc(24, 0), EndsAtUtc = Utc(24, 1) }, // next day
            new DrivingSlotEntity { Id = 4, InstructorId = 101, StartsAtUtc = Utc(23, 8), EndsAtUtc = Utc(23, 9) }); // other instructor
        await context.SaveChangesAsync();

        var slots = await new ListMyDrivingSlotsQueryHandler(context, Instructor)
            .Handle(new ListMyDrivingSlotsQuery { FromUtc = Utc(23, 0), ToUtc = Utc(24, 0) }, CancellationToken.None);

        Assert.Equal([2, 1], slots.Select(x => x.Id));
    }

    [Theory]
    [InlineData(9, true)]
    [InlineData(8, false)] // same as the start
    [InlineData(7, false)]
    public void Validator_EndMustBeAfterStart(int endHour, bool isValid)
    {
        var command = new CreateDrivingSlotCommand { StartsAtUtc = Utc(23, 8), EndsAtUtc = Utc(23, endHour) };

        var result = new CreateDrivingSlotCommandValidator().Validate(command);

        Assert.Equal(isValid, result.IsValid);
    }
}
