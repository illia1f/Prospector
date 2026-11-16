using Prospector.Domain.Jobs;

namespace Prospector.Domain.JobApplications;

/// <summary>
/// My application to one job, with its full status history.
/// </summary>
public sealed class JobApplication
{
    private readonly List<StatusChange> _history = [];

    private JobApplication()
    {
    }

    public int Id { get; private set; }

    public int JobId { get; private set; }

    public Job Job { get; private set; } = null!;

    public JobApplicationStatus Status { get; private set; }

    public DateTimeOffset? AppliedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<StatusChange> History => _history;

    public static JobApplication Create(Job job, DateTimeOffset createdAt)
    {
        var application = new JobApplication { Job = job, Status = JobApplicationStatus.Saved, CreatedAt = createdAt };
        application._history.Add(StatusChange.Create(JobApplicationStatus.Saved, createdAt));
        return application;
    }

    public void MoveTo(JobApplicationStatus status, DateTimeOffset changedAt)
    {
        if (!JobApplicationStatusTransitions.IsAllowed(Status, status))
        {
            throw new DomainException($"A job application can't move from {Status} to {status}.");
        }

        Status = status;
        if (status == JobApplicationStatus.Applied)
        {
            AppliedAt ??= changedAt;
        }

        _history.Add(StatusChange.Create(status, changedAt));
    }
}
