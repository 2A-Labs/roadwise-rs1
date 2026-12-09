namespace Roadwise.Application.Modules.Candidates.Queries.GetById;

public sealed class GetCandidateByIdQueryDto
{
    public required int Id { get; init; }
    public required string Firstname { get; init; }
    public required string Lastname { get; init; }
    public required string Email { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public required bool IsEnabled { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}
