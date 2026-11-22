using Prospector.Domain.People;

namespace Prospector.Application.People;

/// <summary>
/// One entry of a platform's list of my connections: whose profile it is, the day we connected, and what the list
/// says about them. Without a <paramref name="Name"/> they can be matched with my network but not added to it.
/// <paramref name="ProfileUrl"/> is the profile's link as the list writes it.
/// </summary>
public sealed record ReportedConnection(
    ProfileKey Profile, DateOnly ConnectedOn, string? Name, string? Title, string? Company, string? ProfileUrl);
