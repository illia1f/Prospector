namespace Prospector.Domain.JobApplications;

/// <summary>
/// The pipeline rule: which status changes a job application may make.
/// <list type="bullet">
/// <item>Moves only go forward. An offer needs a Screening or Interviewing stage first.</item>
/// <item>Accepted, Rejected, Ghosted and Withdrawn are final. If a recruiter comes back later, that is a new application.</item>
/// </list>
/// </summary>
public static class JobApplicationStatusTransitions
{
    private static readonly IReadOnlyDictionary<JobApplicationStatus, JobApplicationStatus[]> Next =
        new Dictionary<JobApplicationStatus, JobApplicationStatus[]>
        {
            [JobApplicationStatus.Saved] = [JobApplicationStatus.Applied, JobApplicationStatus.Withdrawn],
            [JobApplicationStatus.Applied] =
            [
                JobApplicationStatus.Screening, JobApplicationStatus.Interviewing,
                JobApplicationStatus.Rejected, JobApplicationStatus.Ghosted, JobApplicationStatus.Withdrawn,
            ],
            [JobApplicationStatus.Screening] =
            [
                JobApplicationStatus.Interviewing, JobApplicationStatus.Offer,
                JobApplicationStatus.Rejected, JobApplicationStatus.Ghosted, JobApplicationStatus.Withdrawn,
            ],
            [JobApplicationStatus.Interviewing] =
            [
                JobApplicationStatus.Offer,
                JobApplicationStatus.Rejected, JobApplicationStatus.Ghosted, JobApplicationStatus.Withdrawn,
            ],
            [JobApplicationStatus.Offer] = [JobApplicationStatus.Accepted, JobApplicationStatus.Rejected, JobApplicationStatus.Withdrawn],
            [JobApplicationStatus.Accepted] = [],
            [JobApplicationStatus.Rejected] = [],
            [JobApplicationStatus.Ghosted] = [],
            [JobApplicationStatus.Withdrawn] = [],
        };

    public static bool IsAllowed(JobApplicationStatus from, JobApplicationStatus to) => GetNextStatuses(from).Contains(to);

    /// <summary>
    /// The statuses an application in <paramref name="from"/> may move to. Empty when <paramref name="from"/> is final.
    /// </summary>
    public static IReadOnlyList<JobApplicationStatus> GetNextStatuses(JobApplicationStatus from) =>
        Next.TryGetValue(from, out var next) ? next : [];
}
