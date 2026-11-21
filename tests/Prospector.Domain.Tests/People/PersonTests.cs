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

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    #endregion

    #region Helpers

    private static Person NewPerson() => Person.Create("Robin Lan", "Principal Software Engineer", company: null, "Redmond", Now);

    #endregion
}
