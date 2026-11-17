namespace Prospector.Application.Searches;

/// <summary>
/// One person as the search source returned them. Needs a profile URL a platform recognises,
/// or <paramref name="ExternalId"/>: the source's own id for this person.
/// </summary>
public sealed record DiscoveredPerson(
    string Name,
    string? Title,
    string? Company,
    string? Location,
    string? ProfileUrl,
    string? ExternalId);
