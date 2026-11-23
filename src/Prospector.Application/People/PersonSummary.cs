using Prospector.Domain.People;

namespace Prospector.Application.People;

public sealed record PersonSummary(
    int Id,
    string Name,
    string? Title,
    string? Company,
    string? Location,
    IReadOnlyList<ProfileSummary> Profiles,
    OutreachStatus Outreach,
    DateTimeOffset OutreachChangedAt,
    DateTimeOffset CreatedAt);
