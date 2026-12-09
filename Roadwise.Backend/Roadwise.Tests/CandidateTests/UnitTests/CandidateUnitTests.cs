using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.Candidates.Commands.Create;
using Roadwise.Application.Modules.Candidates.Queries.GetById;
using Roadwise.Application.Modules.Candidates.Queries.List;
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

    [Fact]
    public async Task List_ShowsOnlyCandidates_AndSearchesByName()
    {
        using var context = GetInMemoryDbContext();
        var create = new CreateCandidateCommandHandler(context, new PasswordHasher<RoadwiseUserEntity>());
        await create.Handle(NewCommand("amar@roadwise.local"), CancellationToken.None);
        context.Users.Add(new RoadwiseUserEntity { Firstname = "Amar", Lastname = "Instruktor", Email = "i@roadwise.local", IsInstructor = true });
        await context.SaveChangesAsync();

        var result = await new ListCandidatesQueryHandler(context)
            .Handle(new ListCandidatesQuery { Search = "amar" }, CancellationToken.None);

        var only = Assert.Single(result.Items); // the instructor named Amar is not listed
        Assert.Equal("amar@roadwise.local", only.Email);
    }

    [Fact]
    public async Task GetById_UserIsNotCandidate_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var instructor = new RoadwiseUserEntity { Firstname = "Ina", Lastname = "Instruktor", Email = "i@roadwise.local", IsInstructor = true };
        context.Users.Add(instructor);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => new GetCandidateByIdQueryHandler(context)
            .Handle(new GetCandidateByIdQuery { Id = instructor.Id }, CancellationToken.None));
    }
}
