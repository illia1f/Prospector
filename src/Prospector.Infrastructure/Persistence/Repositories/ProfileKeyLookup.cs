using Prospector.Application.Prospects;
using Prospector.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class ProfileKeyLookup(ProspectorDbContext db) : IProfileKeyLookup
{
    public async Task<IReadOnlySet<ProfileKey>> FindKnownAsync(IReadOnlyCollection<ProfileKey> keys, CancellationToken cancellationToken)
    {
        if (keys.Count == 0)
        {
            return new HashSet<ProfileKey>();
        }

        var wanted = keys.ToList();
        var inProfiles = await db.Profiles.Where(p => wanted.Contains(p.Key)).Select(p => p.Key).ToListAsync(cancellationToken);
        var inProspects = await db.Prospects.Where(p => wanted.Contains(p.Key)).Select(p => p.Key).ToListAsync(cancellationToken);
        return inProfiles.Concat(inProspects).ToHashSet();
    }
}
