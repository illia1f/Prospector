namespace Prospector.Application.JobApplications;

public sealed class ListJobApplications(IJobApplicationQueries applications)
{
    public Task<IReadOnlyList<JobApplicationSummary>> HandleAsync(CancellationToken cancellationToken) =>
        applications.ListAsync(cancellationToken);
}
