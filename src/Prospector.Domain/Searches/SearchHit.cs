using Prospector.Domain.People;

namespace Prospector.Domain.Searches;

/// <summary>
/// Records that a search returned a profile, new or not. Answers "which search found whom".
/// </summary>
public sealed class SearchHit
{
    private SearchHit()
    {
    }

    public int SearchId { get; private set; }

    public ProfileKey Key { get; private set; } = null!;

    public DateTimeOffset FirstSeenAt { get; private set; }

    internal static SearchHit Create(ProfileKey key, DateTimeOffset seenAt) => new() { Key = key, FirstSeenAt = seenAt };
}
