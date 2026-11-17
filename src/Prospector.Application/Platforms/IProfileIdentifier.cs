using Prospector.Domain.People;

namespace Prospector.Application.Platforms;

/// <summary>
/// Knows one platform's profile URLs. Add an implementation (and register it) for each platform
/// whose profile URL should identify a person whichever source found them.
/// </summary>
public interface IProfileIdentifier
{
    /// <summary>
    /// The key of the profile this URL points to, or null when it is not a profile on this platform.
    /// </summary>
    ProfileKey? TryIdentify(Uri profileUrl);
}
