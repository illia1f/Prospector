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
        var identified = Identify(profileUrl);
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

    private ProfileKey? Identify(string? profileUrl)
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

        return Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ? uri : null;
    }
}
