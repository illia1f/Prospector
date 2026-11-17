using Prospector.Domain.Prospects;

namespace Prospector.Application.Prospects;

public sealed record ProspectSummary(
    int Id,
    string Name,
    string? Title,
    string? Company,
    string? Location,
    string? ProfileUrl,
    string ProfileKey,
    ProspectStatus Status,
    int? Score,
    string? ScoreReasons,
    int? TargetJobId,
    DateTimeOffset DiscoveredAt,
    DateTimeOffset? SnoozedUntil);
