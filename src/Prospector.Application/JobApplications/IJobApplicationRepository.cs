using Prospector.Domain.JobApplications;

namespace Prospector.Application.JobApplications;

public interface IJobApplicationRepository
{
    /// <summary>
    /// The application with its status history.
    /// </summary>
    Task<JobApplication?> FindAsync(int id, CancellationToken cancellationToken);

    void Add(JobApplication application);
}
