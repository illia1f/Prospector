namespace Prospector.Domain.JobApplications;

/// <summary>
/// One entry in a job application's history: it moved to <see cref="Status"/> at <see cref="ChangedAt"/>.
/// </summary>
public sealed class StatusChange
{
    private StatusChange()
    {
    }

    public int Id { get; private set; }

    public int JobApplicationId { get; private set; }

    public JobApplicationStatus Status { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    internal static StatusChange Create(JobApplicationStatus status, DateTimeOffset changedAt) =>
        new() { Status = status, ChangedAt = changedAt };
}
