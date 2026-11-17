using Prospector.Domain.Prospects;

namespace Prospector.Application.Prospects;

public interface IProspectQueries
{
    /// <summary>
    /// Prospects in any of <paramref name="statuses"/>, best score first.
    /// </summary>
    Task<IReadOnlyList<ProspectSummary>> ListAsync(IReadOnlyCollection<ProspectStatus> statuses, int limit, CancellationToken cancellationToken);

    /// <summary>
    /// What needs my decision: New and Evaluated prospects, plus Snoozed ones whose snooze ended by <paramref name="now"/>.
    /// </summary>
    Task<IReadOnlyList<ProspectSummary>> ListTriageAsync(DateTimeOffset now, int limit, CancellationToken cancellationToken);
}
