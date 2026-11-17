using Prospector.Domain.Prospects;

namespace Prospector.Application.Prospects;

public interface IProspectRepository
{
    Task<Prospect?> FindAsync(int id, CancellationToken cancellationToken);

    void AddRange(IEnumerable<Prospect> prospects);
}
