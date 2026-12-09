using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Candidates.Commands.Create;
using Roadwise.Domain.Entities.Identity;

namespace Roadwise.Tests.CandidateTests.UnitTests;

public class CandidateUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        return new DatabaseContext(options, new FakeTimeProvider());
    }

    private static CreateCandidateCommand NewCommand(string email) => new()
    {
        Firstname = "Amar",
        Lastname = "Hodžić",
        Email = email,
        Password = "Kandidat123!"
    };

    [Fact]
    public async Task Create_NewEmail_SavesUserWithCandidateRole()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateCandidateCommandHandler(context, new PasswordHasher<RoadwiseUserEntity>());

        int id = await handler.Handle(NewCommand(" Amar@Roadwise.local "), CancellationToken.None);

        var user = await context.Users.SingleAsync(x => x.Id == id);
        Assert.True(user.IsCandidate);
        Assert.False(user.IsInstructor);
        Assert.False(user.IsAdmin);
        Assert.Equal("amar@roadwise.local", user.Email); // trimmed and lower case
    }

    [Fact]
    public async Task Create_EmailAlreadyExists_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateCandidateCommandHandler(context, new PasswordHasher<RoadwiseUserEntity>());
        await handler.Handle(NewCommand("amar@roadwise.local"), CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(
            () => handler.Handle(NewCommand("AMAR@roadwise.local"), CancellationToken.None));
    }
}
