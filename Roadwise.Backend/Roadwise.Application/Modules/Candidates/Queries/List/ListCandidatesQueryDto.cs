namespace Roadwise.Application.Modules.Candidates.Queries.List;

public sealed class ListCandidatesQueryDto
{
    public required int Id { get; init; }
    public required string Firstname { get; init; }
    public required string Lastname { get; init; }
    public required string Email { get; init; }
    public string? City { get; init; }
    public required bool IsEnabled { get; init; }
}
