namespace Roadwise.Application.Modules.Candidates.Commands.Create;

/// <summary>
/// An instructor adds a new candidate. This creates a login account with the candidate role,
/// so the candidate can sign in with this email and password.
/// </summary>
public sealed class CreateCandidateCommand : IRequest<int>
{
    public string Firstname { get; init; } = string.Empty;

    public string Lastname { get; init; } = string.Empty;

    /// <summary>Login email; must not belong to another account.</summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>First password, which the instructor gives to the candidate.</summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>Street and house number. (optional)</summary>
    public string? Address { get; init; }

    /// <summary>City. (optional)</summary>
    public string? City { get; init; }
}
