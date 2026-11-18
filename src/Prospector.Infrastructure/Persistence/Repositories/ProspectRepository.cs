using Prospector.Application.Prospects;
using Prospector.Domain.Prospects;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class ProspectRepository(ProspectorDbContext db) : IProspectRepository
{
    public async Task<Prospect?> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Prospects.FindAsync([id], cancellationToken);

    public void AddRange(IEnumerable<Prospect> prospects) => db.Prospects.AddRange(prospects);
}
