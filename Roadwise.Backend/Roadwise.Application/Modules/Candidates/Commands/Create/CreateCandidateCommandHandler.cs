namespace Roadwise.Application.Modules.Candidates.Commands.Create;

public sealed class CreateCandidateCommandHandler(
    IAppDbContext ctx,
    IPasswordHasher<RoadwiseUserEntity> hasher)
    : IRequestHandler<CreateCandidateCommand, int>
{
    public async Task<int> Handle(CreateCandidateCommand request, CancellationToken ct)
    {
        // Same email check as registration: case-insensitive, 409 if it is taken.
        var email = request.Email.Trim().ToLowerInvariant();
        if (await ctx.Users.AnyAsync(u => u.Email.ToLower() == email, ct))
            throw new RoadwiseConflictException("Email je već registrovan.");

        // The only difference from registration: the new account is a candidate.
        var candidate = new RoadwiseUserEntity
        {
            Firstname = request.Firstname.Trim(),
            Lastname = request.Lastname.Trim(),
            Email = email,
            Address = request.Address.TrimToNull(),
            City = request.City.TrimToNull(),
            IsAdmin = false,
            IsInstructor = false,
            IsCandidate = true,
            IsEnabled = true
        };
        candidate.PasswordHash = hasher.HashPassword(candidate, request.Password);

        ctx.Users.Add(candidate);
        await ctx.SaveChangesAsync(ct);

        return candidate.Id;
    }
}
