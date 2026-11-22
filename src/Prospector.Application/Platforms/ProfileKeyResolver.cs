using Prospector.Domain;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Platforms;

/// <summary>
/// Picks the most stable key for a discovered person: a profile URL some platform recognises first,
/// so the same person found on two sources is one key; otherwise the source's own id for them.
/// </summary>
public sealed class ProfileKeyResolver(IEnumerable<IProfileIdentifier> identifiers)
{
    private const string SchemeSeparator = "://";

    public ProfileKey Resolve(PlatformId source, string? profileUrl, string? externalId)
    {
        var identified = TryIdentify(profileUrl);
        if (identified is not null)
        {
            return identified;
        }

        if (string.IsNullOrWhiteSpace(externalId))
        {
            throw new DomainException($"A person from '{source}' needs a recognised profile URL or an external id.");
        }

        return ProfileKey.Create(source, externalId);
    }

    /// <summary>
    /// The key of the profile this URL points to, or null when no platform recognises it as one of its profiles.
    /// </summary>
    public ProfileKey? TryIdentify(string? profileUrl)
    {
        var url = ParseUrl(profileUrl);
        return url is null
            ? null
            : identifiers.Select(identifier => identifier.TryIdentify(url)).FirstOrDefault(key => key is not null);
    }

    /// <summary>
    /// Sources often return URLs without a scheme (<c>linkedin.com/in/jane</c>).
    /// </summary>
    private static Uri? ParseUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var candidate = url.Trim();
        if (!candidate.Contains(SchemeSeparator, StringComparison.Ordinal))
        {
            candidate = Uri.UriSchemeHttps + SchemeSeparator + candidate;
        }

        return Uri.TryCreate(candidate, UriKind.Absolute, out var uri) && IsWebLink(uri) ? uri : null;
    }

    // A profile URL is shown as a link, and "javascript://linkedin.com/in/jane" names LinkedIn's host too.
    private static bool IsWebLink(Uri url) => url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp;
}
