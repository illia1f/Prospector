using Prospector.Application.JobApplications;
using Prospector.Domain.JobApplications;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class JobApplicationRepository(ProspectorDbContext db) : IJobApplicationRepository
{
    public Task<JobApplication?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.JobApplications.Include(a => a.History).SingleOrDefaultAsync(a => a.Id == id, cancellationToken);

    public void Add(JobApplication application) => db.JobApplications.Add(application);
}
