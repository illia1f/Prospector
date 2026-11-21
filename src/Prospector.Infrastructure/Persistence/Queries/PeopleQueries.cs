using Prospector.Application.People;
using Prospector.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Queries;

internal sealed class PeopleQueries(ProspectorDbContext db) : IPeopleQueries
{
    public async Task<IReadOnlyList<PersonSummary>> FindAsync(string? name, string? company, int limit, CancellationToken cancellationToken)
    {
        var people = db.People.AsNoTracking()
            .Include(p => p.Company)
            .Include(p => p.Profiles)
            .Include(p => p.OutreachHistory)
            .AsSplitQuery();

        // SQLite's LIKE is case-insensitive for ASCII.
        if (!string.IsNullOrWhiteSpace(name))
        {
            people = people.Where(p => EF.Functions.Like(p.Name, $"%{name.Trim()}%"));
        }

        if (!string.IsNullOrWhiteSpace(company))
        {
            people = people.Where(p => p.Company != null && EF.Functions.Like(p.Company.Name, $"%{company.Trim()}%"));
        }

        var found = await people.OrderBy(p => p.Name).Take(limit).ToListAsync(cancellationToken);
        return found.Select(ToSummary).ToList();
    }

    private static PersonSummary ToSummary(Person p) => new(
        p.Id,
        p.Name,
        p.Title,
        p.Company?.Name,
        p.Location,
        p.Profiles.Select(profile => new ProfileSummary(profile.Key.Value, profile.Key.Platform.Value, profile.Url)).ToList(),
        p.Outreach,
        p.OutreachChangedAt);
}
