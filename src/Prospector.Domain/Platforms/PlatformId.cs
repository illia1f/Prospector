namespace Prospector.Domain.Platforms;

/// <summary>
/// Short name of a platform, e.g. <c>clay</c> or <c>linkedin</c>. It names the source of a search
/// and the platform part of a key such as <c>linkedin:john-doe-123</c>.
/// </summary>
public sealed record PlatformId
{
    private PlatformId(string value) => Value = value;

    public string Value { get; }

    /// <summary>
    /// Trims and lowercases, so any spelling of a name is the same platform.
    /// </summary>
    public static PlatformId From(string? value)
    {
        var slug = value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (slug.Length == 0 || !slug.All(IsSlugCharacter))
        {
            throw new DomainException($"'{value}' is not a platform name. Use lowercase letters, digits and hyphens, e.g. 'clay'.");
        }

        return new PlatformId(slug);
    }

    public override string ToString() => Value;

    private static bool IsSlugCharacter(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
}
