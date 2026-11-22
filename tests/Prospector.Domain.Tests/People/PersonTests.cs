using Prospector.Domain.People;

namespace Prospector.Domain.Tests.People;

public sealed class PersonTests
{
    [Fact]
    public void Given_Name_When_Create_Then_StartsNotContactedWithOneHistoryEntry()
    {
        var person = NewPerson();

        person.Outreach.ShouldBe(OutreachStatus.NotContacted);
        person.OutreachHistory.ShouldHaveSingleItem().ChangedAt.ShouldBe(Now);
    }

    [Fact]
    public void Given_ConnectionDay_When_CreateConnected_Then_StartsConnectedSinceThatDay()
    {
        var person = Person.CreateConnected("Robin Lan", "Principal Software Engineer", company: null, new DateOnly(2019, 3, 5), Now);

        person.Outreach.ShouldBe(OutreachStatus.Connected);
        person.CreatedAt.ShouldBe(Now);
        var entry = person.OutreachHistory.ShouldHaveSingleItem();
        entry.Status.ShouldBe(OutreachStatus.Connected);
        entry.ChangedAt.ShouldBe(new DateTimeOffset(2019, 3, 5, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Given_ConnectionDayNotStartedYet_When_CreateConnected_Then_DatesItNow()
    {
        var person = Person.CreateConnected("Robin Lan", title: null, company: null, ToDay(Now.AddDays(1)), Now);

        person.OutreachChangedAt.ShouldBe(Now);
    }

    [Fact]
    public void Given_BlankName_When_CreateConnected_Then_Throws() =>
        Should.Throw<DomainException>(() => Person.CreateConnected(" ", title: null, company: null, ToDay(Now), Now));

    [Fact]
    public void Given_NewPerson_When_ChangeOutreach_Then_RecordsStatusAndWhen()
    {
        var person = NewPerson();

        person.ChangeOutreach(OutreachStatus.RequestSent, Now.AddDays(1));
        person.ChangeOutreach(OutreachStatus.Connected, Now.AddDays(4));

        person.Outreach.ShouldBe(OutreachStatus.Connected);
        person.OutreachHistory.Count.ShouldBe(3);
        person.OutreachChangedAt.ShouldBe(Now.AddDays(4));
    }

    [Fact]
    public void Given_ConnectedPerson_When_ChangeOutreach_Then_AllowsGoingBack()
    {
        var person = NewPerson();
        person.ChangeOutreach(OutreachStatus.Connected, Now.AddDays(1));

        person.ChangeOutreach(OutreachStatus.RequestSent, Now.AddDays(2));

        person.Outreach.ShouldBe(OutreachStatus.RequestSent);
    }

    [Fact]
    public void Given_SameStatus_When_ChangeOutreach_Then_Throws() =>
        Should.Throw<DomainException>(() => NewPerson().ChangeOutreach(OutreachStatus.NotContacted, Now));

    [Theory]
    [InlineData(OutreachStatus.NotContacted)]
    [InlineData(OutreachStatus.RequestSent)]
    public void Given_NotConnectedYet_When_ConfirmConnection_Then_BecomesConnectedOnTheReportedDay(OutreachStatus status)
    {
        var person = NewPersonAt(status);

        person.ConfirmConnection(ToDay(Now.AddDays(3)), Now.AddDays(5));

        person.Outreach.ShouldBe(OutreachStatus.Connected);
        person.OutreachChangedAt.ShouldBe(new DateTimeOffset(2026, 11, 24, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Given_ConnectionReportedBeforeTheLastStep_When_ConfirmConnection_Then_DatesItAtThatStep()
    {
        var person = NewPersonAt(OutreachStatus.RequestSent);

        person.ConfirmConnection(ToDay(LastStepAt), Now.AddDays(5));

        person.OutreachHistory.Last().Status.ShouldBe(OutreachStatus.Connected);
        person.OutreachHistory.Last().ChangedAt.ShouldBe(LastStepAt);
    }

    [Fact]
    public void Given_ConnectionReportedForADayNotStartedYet_When_ConfirmConnection_Then_DatesItNow()
    {
        var person = NewPersonAt(OutreachStatus.RequestSent);
        var now = Now.AddDays(5);

        person.ConfirmConnection(ToDay(now.AddDays(1)), now);

        person.OutreachChangedAt.ShouldBe(now);
    }

    [Theory]
    [InlineData(OutreachStatus.Connected)]
    [InlineData(OutreachStatus.Messaged)]
    [InlineData(OutreachStatus.Replied)]
    public void Given_AlreadyConnectedOrFurther_When_ConfirmConnection_Then_Throws(OutreachStatus status)
    {
        var person = NewPersonAt(status);

        Should.Throw<DomainException>(() => person.ConfirmConnection(ToDay(Now.AddDays(3)), Now.AddDays(5)));

        person.Outreach.ShouldBe(status);
    }

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastStepAt = Now.AddDays(1);

    #endregion

    #region Helpers

    private static Person NewPerson() => Person.Create("Robin Lan", "Principal Software Engineer", company: null, "Redmond", Now);

    // Added at Now; moved to the given status at LastStepAt, unless that is where a new person starts.
    private static Person NewPersonAt(OutreachStatus status)
    {
        var person = NewPerson();
        if (status != person.Outreach)
        {
            person.ChangeOutreach(status, LastStepAt);
        }

        return person;
    }

    private static DateOnly ToDay(DateTimeOffset moment) => DateOnly.FromDateTime(moment.UtcDateTime);

    #endregion
}
