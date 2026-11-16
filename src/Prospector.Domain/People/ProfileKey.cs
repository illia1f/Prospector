using Prospector.Domain.Platforms;

namespace Prospector.Domain.People;

/// <summary>
/// Stable identity of one person's profile, used to deduplicate people across searches and sources.
/// Stored as <c>&lt;platform&gt;:&lt;id&gt;</c>, e.g. <c>linkedin:john-doe-123</c>.
/// </summary>
public sealed record ProfileKey
{
    private const char Separator = ':';

    private ProfileKey(PlatformId platform, string id)
    {
        Platform = platform;
        Id = id;
    }

    public PlatformId Platform { get; }

    /// <summary>
    /// The profile's id on <see cref="Platform"/>, in the spelling that platform's rules produce.
    /// </summary>
    public string Id { get; }

    public string Value => $"{Platform.Value}{Separator}{Id}";

    public static ProfileKey Create(PlatformId platform, string? id)
    {
        var trimmed = id?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"A '{platform}' profile key needs an id.");
        }

        return new ProfileKey(platform, trimmed);
    }

    /// <summary>
    /// Restores a key from its stored text. The id may itself contain the separator.
    /// </summary>
    public static ProfileKey Parse(string value)
    {
        var separatorAt = value.IndexOf(Separator);
        if (separatorAt <= 0)
        {
            throw new DomainException($"Unknown profile key format: '{value}'.");
        }

        return Create(PlatformId.From(value[..separatorAt]), value[(separatorAt + 1)..]);
    }

    public override string ToString() => Value;
}
