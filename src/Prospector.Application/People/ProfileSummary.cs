namespace Prospector.Application.People;

/// <summary>
/// One profile of a person: its key, the platform that key belongs to, and the link when there is one.
/// </summary>
public sealed record ProfileSummary(string Key, string Platform, string? Url);
