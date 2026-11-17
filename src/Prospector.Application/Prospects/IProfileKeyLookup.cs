using Prospector.Domain.People;

namespace Prospector.Application.Prospects;

public interface IProfileKeyLookup
{
    /// <summary>
    /// The subset of <paramref name="keys"/> already stored as a person's profile or as a prospect (any status).
    /// </summary>
    Task<IReadOnlySet<ProfileKey>> FindKnownAsync(IReadOnlyCollection<ProfileKey> keys, CancellationToken cancellationToken);
}
