using Prospector.Application.Prospects;
using Prospector.Domain.Prospects;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Queries;

internal sealed class ProspectQueries(ProspectorDbContext db) : IProspectQueries
{
    public async Task<IReadOnlyList<ProspectSummary>> ListAsync(
        IReadOnlyCollection<ProspectStatus> statuses,
        int limit,
        CancellationToken cancellationToken)
    {
        var wanted = statuses.ToList();
        var prospects = await TakeBestFirst(db.Prospects.Where(p => wanted.Contains(p.Status)), limit).ToListAsync(cancellationToken);
        return prospects.Select(ToSummary).ToList();
    }

    public async Task<IReadOnlyList<ProspectSummary>> ListTriageAsync(DateTimeOffset now, int limit, CancellationToken cancellationToken)
    {
        var waiting = db.Prospects.Where(p =>
            p.Status == ProspectStatus.New ||
            p.Status == ProspectStatus.Evaluated ||
            (p.Status == ProspectStatus.Snoozed && p.SnoozedUntil <= now));

        var prospects = await TakeBestFirst(waiting, limit).ToListAsync(cancellationToken);
        return prospects.Select(ToSummary).ToList();
    }

    private static IQueryable<Prospect> TakeBestFirst(IQueryable<Prospect> prospects, int limit) =>
        prospects.AsNoTracking().OrderByDescending(p => p.Score).ThenBy(p => p.DiscoveredAt).Take(limit);

    private static ProspectSummary ToSummary(Prospect p) => new(
        p.Id,
        p.Name,
        p.Title,
        p.CompanyName,
        p.Location,
        p.ProfileUrl,
        p.Key.Value,
        p.Status,
        p.Score,
        p.ScoreReasons,
        p.TargetJobId,
        p.DiscoveredAt,
        p.SnoozedUntil);
}
