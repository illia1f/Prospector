using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;

namespace Prospector.Domain.Tests.Prospects;

public sealed class ProspectTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankOptionalDetails_When_Discover_Then_StoresThemAsMissing(string blank)
    {
        var prospect = Prospect.Discover(
            ProfileKey.Create(PlatformId.From("linkedin"), "jane"),
            new ProspectProfile("Jane Doe", blank, blank, blank, blank, blank),
            PlatformId.From("clay"),
            targetJobId: null,
            Now);

        prospect.Title.ShouldBeNull();
        prospect.CompanyName.ShouldBeNull();
        prospect.Location.ShouldBeNull();
        prospect.ProfileUrl.ShouldBeNull();
        prospect.ExternalId.ShouldBeNull();
    }

    [Fact]
    public void Given_ValidScore_When_Evaluate_Then_StoresScoreAndMovesToEvaluated()
    {
        var prospect = NewProspect();

        prospect.Evaluate(8, " EM of target team ");

        prospect.Status.ShouldBe(ProspectStatus.Evaluated);
        prospect.Score.ShouldBe(8);
        prospect.ScoreReasons.ShouldBe("EM of target team");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void Given_ScoreOutOfRange_When_Evaluate_Then_Throws(int score) =>
        Should.Throw<DomainException>(() => NewProspect().Evaluate(score, "x"));

    [Fact]
    public void Given_NewProspect_When_Accept_Then_LinksThePerson()
    {
        var prospect = NewProspect();
        var person = Person.Create("Jane Doe", "EM", company: null, location: null, Now);

        prospect.Accept(person, Now);

        prospect.Status.ShouldBe(ProspectStatus.Accepted);
        prospect.Person.ShouldBeSameAs(person);
    }

    [Fact]
    public void Given_RejectedProspect_When_Accept_Then_Throws()
    {
        var prospect = NewProspect();
        prospect.Reject(RejectScope.Person, note: null, Now);

        Should.Throw<DomainException>(() => prospect.Accept(Person.Create("Jane", null, null, null, Now), Now));
    }

    [Fact]
    public void Given_DecidedProspect_When_Evaluate_Then_Throws()
    {
        var prospect = NewProspect();
        prospect.Reject(RejectScope.Company, "wrong team", Now);

        Should.Throw<DomainException>(() => prospect.Evaluate(5, "x"));
    }

    [Fact]
    public void Given_EndInThePast_When_Snooze_Then_Throws() =>
        Should.Throw<DomainException>(() => NewProspect().Snooze(Now.AddDays(-1), Now));

    [Fact]
    public void Given_SnoozedProspect_When_Accept_Then_IsAllowed()
    {
        var prospect = NewProspect();
        prospect.Snooze(Now.AddDays(30), Now);

        prospect.Accept(Person.Create("Jane", null, null, null, Now), Now.AddDays(31));

        prospect.Status.ShouldBe(ProspectStatus.Accepted);
    }

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    #endregion

    #region Helpers

    private static Prospect NewProspect() => Prospect.Discover(
        ProfileKey.Create(PlatformId.From("linkedin"), "jane"),
        new ProspectProfile("Jane Doe", "EM", "Monzo", "London", "linkedin.com/in/jane", ExternalId: null),
        PlatformId.From("clay"),
        targetJobId: null,
        Now);

    #endregion
}
