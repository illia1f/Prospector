using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Platforms.LinkedIn;

/// <summary>
/// <c>https://www.linkedin.com/in/John-Doe-123/?trk=x</c> becomes <c>linkedin:john-doe-123</c>.
/// </summary>
public sealed class LinkedInProfileIdentifier : IProfileIdentifier
{
    private const string Host = "linkedin.com";
    private const string ProfileSegment = "in";

    private static readonly PlatformId Platform = PlatformId.From("linkedin");

    public ProfileKey? TryIdentify(Uri profileUrl)
    {
        if (!IsLinkedInHost(profileUrl.Host))
        {
            return null;
        }

        var segments = profileUrl.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2 || !segments[0].Equals(ProfileSegment, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var slug = Uri.UnescapeDataString(segments[1]).Trim().ToLowerInvariant();
        return slug.Length == 0 ? null : ProfileKey.Create(Platform, slug);
    }

    private static bool IsLinkedInHost(string host) =>
        host.Equals(Host, StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith("." + Host, StringComparison.OrdinalIgnoreCase);
}
