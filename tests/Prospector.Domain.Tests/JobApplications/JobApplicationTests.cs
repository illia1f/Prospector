using Prospector.Domain.Companies;
using Prospector.Domain.JobApplications;
using Prospector.Domain.Jobs;

namespace Prospector.Domain.Tests.JobApplications;

public sealed class JobApplicationTests
{
    [Fact]
    public void Given_Job_When_Create_Then_StartsSavedWithOneHistoryEntry()
    {
        var application = NewApplication();

        application.Status.ShouldBe(JobApplicationStatus.Saved);
        application.History.ShouldHaveSingleItem();
    }

    [Fact]
    public void Given_SavedApplication_When_MoveTo_Then_SetsAppliedAtOnceAndRecordsHistory()
    {
        var application = NewApplication();

        application.MoveTo(JobApplicationStatus.Applied, Now.AddDays(1));
        application.MoveTo(JobApplicationStatus.Screening, Now.AddDays(5));

        application.AppliedAt.ShouldBe(Now.AddDays(1));
        application.History.Count.ShouldBe(3);
        application.Status.ShouldBe(JobApplicationStatus.Screening);
    }

    [Fact]
    public void Given_SameStatus_When_MoveTo_Then_Throws() =>
        Should.Throw<DomainException>(() => NewApplication().MoveTo(JobApplicationStatus.Saved, Now));

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    #endregion

    #region Helpers

    private static JobApplication NewApplication() =>
        JobApplication.Create(Job.Create(Company.Create("Monzo", Now), "Backend Engineer", null, null, Now), Now);

    #endregion
}
