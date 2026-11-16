namespace Prospector.Domain.Prospects;

/// <summary>
/// What a source told us about a discovered person.
/// </summary>
public sealed record ProspectProfile(
    string Name,
    string? Title,
    string? CompanyName,
    string? Location,
    string? ProfileUrl,
    string? ExternalId);
