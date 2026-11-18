using Prospector.Application.JobApplications;
using Prospector.Domain.JobApplications;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Queries;

internal sealed class JobApplicationQueries(ProspectorDbContext db) : IJobApplicationQueries
{
    public async Task<IReadOnlyList<JobApplicationSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var applications = await db.JobApplications
            .AsNoTracking()
            .Include(a => a.Job).ThenInclude(j => j.Company)
            .Include(a => a.History)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return applications.Select(ToSummary).OrderByDescending(a => a.LastChangedAt).ToList();
    }

    private static JobApplicationSummary ToSummary(JobApplication a) => new(
        a.Id,
        a.Job.Company.Name,
        a.Job.Title,
        a.Job.Url,
        a.Status,
        a.CreatedAt,
        a.AppliedAt,
        a.History.Max(change => change.ChangedAt));
}
