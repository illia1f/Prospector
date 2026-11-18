namespace Prospector.Application.JobApplications;

public interface IJobApplicationQueries
{
    /// <summary>
    /// All applications, most recently changed first.
    /// </summary>
    Task<IReadOnlyList<JobApplicationSummary>> ListAsync(CancellationToken cancellationToken);
}
