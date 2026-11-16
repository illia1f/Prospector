using Prospector.Domain.JobApplications;

namespace Prospector.Domain.Tests.JobApplications;

public sealed class JobApplicationStatusTransitionsTests
{
    [Theory]
    [InlineData(JobApplicationStatus.Saved, JobApplicationStatus.Applied)]
    [InlineData(JobApplicationStatus.Applied, JobApplicationStatus.Screening)]
    [InlineData(JobApplicationStatus.Applied, JobApplicationStatus.Interviewing)]
    [InlineData(JobApplicationStatus.Screening, JobApplicationStatus.Offer)]
    [InlineData(JobApplicationStatus.Interviewing, JobApplicationStatus.Offer)]
    [InlineData(JobApplicationStatus.Offer, JobApplicationStatus.Accepted)]
    [InlineData(JobApplicationStatus.Applied, JobApplicationStatus.Ghosted)]
    [InlineData(JobApplicationStatus.Interviewing, JobApplicationStatus.Rejected)]
    public void Given_ForwardMove_When_IsAllowed_Then_ReturnsTrue(JobApplicationStatus from, JobApplicationStatus to) =>
        JobApplicationStatusTransitions.IsAllowed(from, to).ShouldBeTrue();

    [Theory]
    [InlineData(JobApplicationStatus.Applied, JobApplicationStatus.Offer)] // needs a screening or interview first
    [InlineData(JobApplicationStatus.Saved, JobApplicationStatus.Offer)]
    [InlineData(JobApplicationStatus.Interviewing, JobApplicationStatus.Applied)] // no going back
    [InlineData(JobApplicationStatus.Saved, JobApplicationStatus.Saved)]
    public void Given_SkipOrBackwardMove_When_IsAllowed_Then_ReturnsFalse(JobApplicationStatus from, JobApplicationStatus to) =>
        JobApplicationStatusTransitions.IsAllowed(from, to).ShouldBeFalse();

    [Theory]
    [InlineData(JobApplicationStatus.Rejected)]
    [InlineData(JobApplicationStatus.Ghosted)]
    [InlineData(JobApplicationStatus.Accepted)]
    [InlineData(JobApplicationStatus.Withdrawn)]
    public void Given_FinalStatus_When_GetNextStatuses_Then_IsEmpty(JobApplicationStatus final) =>
        JobApplicationStatusTransitions.GetNextStatuses(final).ShouldBeEmpty();

    [Fact]
    public void Given_EveryNonFinalStatus_When_GetNextStatuses_Then_HasAnExplicitRule()
    {
        // A new enum member must be added to the transition table on purpose, not fall through as "final".
        var nonFinal = Enum.GetValues<JobApplicationStatus>()
            .Where(s => s is not (JobApplicationStatus.Accepted or JobApplicationStatus.Rejected or JobApplicationStatus.Ghosted or JobApplicationStatus.Withdrawn));

        nonFinal.ShouldAllBe(status => JobApplicationStatusTransitions.GetNextStatuses(status).Count > 0);
    }
}
