namespace Prospector.Domain.People;

/// <summary>
/// One platform profile of a person, identified by its <see cref="ProfileKey"/>.
/// </summary>
public sealed class Profile
{
    private Profile()
    {
    }

    public int Id { get; private set; }

    public int PersonId { get; private set; }

    public ProfileKey Key { get; private set; } = null!;

    public string? Url { get; private set; }

    public DateTimeOffset AddedAt { get; private set; }

    internal static Profile Create(ProfileKey key, string? url, DateTimeOffset addedAt) =>
        new() { Key = key, Url = url?.Trim(), AddedAt = addedAt };
}
