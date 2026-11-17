using Prospector.Application.Common;
using Prospector.Domain.Prospects;

namespace Prospector.Application.Prospects;

/// <summary>
/// Lists prospects by status; with no status given, the New ones waiting to be scored.
/// </summary>
public sealed class ListProspects(IProspectQueries prospects)
{
    public Task<IReadOnlyList<ProspectSummary>> HandleAsync(
        IReadOnlyCollection<ProspectStatus> statuses,
        int limit,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<ProspectStatus> effective = statuses.Count == 0 ? [ProspectStatus.New] : statuses;
        return prospects.ListAsync(effective, QueryLimits.Clamp(limit), cancellationToken);
    }
}
