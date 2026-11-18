using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Domain.JobApplications;
using Prospector.Domain.Jobs;

namespace Prospector.Application.JobApplications;

/// <summary>
/// Starts tracking a job: creates the job and a Saved application for it.
/// </summary>
public sealed class TrackJob(
    CompanyDirectory companies,
    IJobApplicationRepository applications,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <returns>
    /// The new job application's id.
    /// </returns>
    public async Task<int> HandleAsync(TrackJobCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var company = await companies.FindOrCreateAsync(command.CompanyName, cancellationToken);
        var job = Job.Create(company, command.Title, command.Url, command.Location, now);
        var application = JobApplication.Create(job, now);

        applications.Add(application);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return application.Id;
    }
}
