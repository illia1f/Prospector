namespace Prospector.Domain.JobApplications;

/// <summary>
/// Where a job application stands. Stored as text, so renaming a member needs a migration.
/// </summary>
public enum JobApplicationStatus
{
    Saved,
    Applied,
    Screening,
    Interviewing,
    Offer,
    Accepted,
    Rejected,
    Ghosted,
    Withdrawn,
}
