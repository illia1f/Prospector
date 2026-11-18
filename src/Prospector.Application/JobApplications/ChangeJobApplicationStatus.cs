using Prospector.Application.Common;
using Prospector.Domain.JobApplications;

namespace Prospector.Application.JobApplications;

/// <summary>
/// Moves an application through the pipeline (rules: <see cref="JobApplicationStatusTransitions"/>).
/// </summary>
public sealed class ChangeJobApplicationStatus(IJobApplicationRepository applications, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(int applicationId, JobApplicationStatus status, CancellationToken cancellationToken)
    {
        var application = await applications.FindAsync(applicationId, cancellationToken)
            ?? throw NotFoundException.Create("Job application", applicationId);
        application.MoveTo(status, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
