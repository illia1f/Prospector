using Prospector.Application.Prospects;
using Prospector.Domain.People;

namespace Prospector.Application.Tests;

/// <summary>
/// The profile keys already stored as a person's or a prospect's. A fake, not a substitute: it answers only for the
/// keys it is asked about, so asking about the wrong ones shows.
/// </summary>
internal sealed class FakeKnownProfiles : IProfileKeyLookup
{
    public HashSet<ProfileKey> Keys { get; } = [];

    public Task<IReadOnlySet<ProfileKey>> FindKnownAsync(IReadOnlyCollection<ProfileKey> keys, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<ProfileKey>>(keys.Where(Keys.Contains).ToHashSet());
}
