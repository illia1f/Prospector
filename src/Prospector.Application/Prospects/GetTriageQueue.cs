using Prospector.Application.Common;

namespace Prospector.Application.Prospects;

/// <summary>
/// The prospects waiting for my accept / reject / snooze decision.
/// </summary>
public sealed class GetTriageQueue(IProspectQueries prospects, TimeProvider clock)
{
    public Task<IReadOnlyList<ProspectSummary>> HandleAsync(int limit, CancellationToken cancellationToken) =>
        prospects.ListTriageAsync(clock.GetUtcNow(), QueryLimits.Clamp(limit), cancellationToken);
}
