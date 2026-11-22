using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Application.People;
using Prospector.Domain;
using Prospector.Domain.Companies;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Tests.People;

public sealed class ConfirmConnectionsTests
{
    [Fact]
    public async Task Given_FoundConnections_When_HandleAsync_Then_MarksEachConnectedSinceTheDayWeConnected()
    {
        var jane = Known(1, OutreachStatus.NotContacted);
        var sam = Known(2, OutreachStatus.RequestSent);

        await Handler().HandleAsync([Found(1, ConnectedOn), Found(2, ConnectedOn)], [], CancellationToken.None);

        jane.Outreach.ShouldBe(OutreachStatus.Connected);
        sam.Outreach.ShouldBe(OutreachStatus.Connected);
        sam.OutreachChangedAt.ShouldBe(new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_ConnectionReportedForADayNotStartedYet_When_HandleAsync_Then_DatesItNow()
    {
        var jane = Known(1, OutreachStatus.RequestSent);

        await Handler().HandleAsync([Found(1, DateOnly.FromDateTime(Now.UtcDateTime).AddDays(1))], [], CancellationToken.None);

        jane.OutreachChangedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task Given_OneMovedOnSinceItWasFound_When_HandleAsync_Then_SavesNothing()
    {
        Known(1, OutreachStatus.RequestSent);
        Known(2, OutreachStatus.Messaged);

        await Should.ThrowAsync<DomainException>(
            () => Handler().HandleAsync([Found(1, ConnectedOn), Found(2, ConnectedOn)], [], CancellationToken.None));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_UnknownPerson_When_HandleAsync_Then_Throws()
    {
        await Should.ThrowAsync<NotFoundException>(() => Handler().HandleAsync([Found(9, ConnectedOn)], [], CancellationToken.None));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_Newcomer_When_HandleAsync_Then_AddsThemConnectedSinceTheDayWeConnected()
    {
        await Handler().HandleAsync([], [Newcomer("sam", "Sam Roe", "Wise")], CancellationToken.None);

        var sam = Added().ShouldHaveSingleItem();
        sam.Name.ShouldBe("Sam Roe");
        sam.Title.ShouldBe("Staff Engineer");
        sam.Company.ShouldNotBeNull().Name.ShouldBe("Wise");
        sam.Outreach.ShouldBe(OutreachStatus.Connected);
        sam.OutreachChangedAt.ShouldBe(new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero));
        var profile = sam.Profiles.ShouldHaveSingleItem();
        profile.Key.ShouldBe(Key("sam"));
        profile.Url.ShouldBe("https://www.linkedin.com/in/sam");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_NewcomersAtTheSameNewCompany_When_HandleAsync_Then_RegistersTheCompanyOnce()
    {
        await Handler().HandleAsync(
            [], [Newcomer("sam", "Sam Roe", "Wise"), Newcomer("kim", "Kim Poe", "wise")], CancellationToken.None);

        var added = Added();
        added.Count.ShouldBe(2);
        added[1].Company.ShouldBeSameAs(added[0].Company);
        _companies.Received(1).Add(Arg.Any<Company>());
    }

    [Fact]
    public async Task Given_NewcomerWithoutACompany_When_HandleAsync_Then_AddsThemWithoutOne()
    {
        await Handler().HandleAsync([], [Newcomer("sam", "Sam Roe", company: null)], CancellationToken.None);

        Added().ShouldHaveSingleItem().Company.ShouldBeNull();
        _companies.DidNotReceive().Add(Arg.Any<Company>());
    }

    [Fact]
    public async Task Given_NewcomerAndOneWhoMovedOnSinceFound_When_HandleAsync_Then_SavesNothing()
    {
        Known(2, OutreachStatus.Messaged);

        await Should.ThrowAsync<DomainException>(
            () => Handler().HandleAsync([Found(2, ConnectedOn)], [Newcomer("sam", "Sam Roe", "Wise")], CancellationToken.None));

        Added().ShouldBeEmpty();
        _companies.DidNotReceive().Add(Arg.Any<Company>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_NewcomerWhoBecameKnownSinceFound_When_HandleAsync_Then_ChangesAndSavesNothing()
    {
        var jane = Known(1, OutreachStatus.RequestSent);
        _knownProfiles.Keys.Add(Key("sam"));

        var error = await Should.ThrowAsync<ConflictException>(
            () => Handler().HandleAsync([Found(1, ConnectedOn)], [Newcomer("sam", "Sam Roe", "Wise")], CancellationToken.None));

        error.Message.ShouldContain("Sam Roe", Case.Sensitive);
        jane.Outreach.ShouldBe(OutreachStatus.RequestSent);
        Added().ShouldBeEmpty();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    #region Initialization

    private static readonly DateOnly ConnectedOn = new(2026, 11, 20);
    private static readonly DateTimeOffset AddedAt = new(2026, 11, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    private readonly IPersonRepository _people = Substitute.For<IPersonRepository>();
    private readonly ICompanyRepository _companies = Substitute.For<ICompanyRepository>();
    private readonly FakeKnownProfiles _knownProfiles = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    #endregion

    #region Helpers

    // The company repository knows no company, as the real one doesn't until a company is saved.
    private ConfirmConnections Handler()
    {
        var clock = new FixedTimeProvider(Now);
        return new ConfirmConnections(_people, new CompanyDirectory(_companies, clock), _knownProfiles, _unitOfWork, clock);
    }

    private List<Person> Added() =>
        [.. _people.ReceivedCalls().Where(call => call.GetMethodInfo().Name == nameof(IPersonRepository.Add))
            .Select(call => (Person)call.GetArguments()[0]!)];

    private static ProfileKey Key(string slug) => ProfileKey.Create(PlatformId.From("linkedin"), slug);

    private static ReportedConnection Newcomer(string slug, string name, string? company) =>
        new(Key(slug), ConnectedOn, name, "Staff Engineer", company, $"https://www.linkedin.com/in/{slug}");

    // Someone in my network under the given id, at the given status since a day after they were added.
    private Person Known(int id, OutreachStatus status)
    {
        var person = Person.Create($"Person {id}", title: null, company: null, location: null, AddedAt);
        if (status != person.Outreach)
        {
            person.ChangeOutreach(status, AddedAt.AddDays(1));
        }

        _people.FindAsync(id, Arg.Any<CancellationToken>()).Returns(person);
        return person;
    }

    private static NewConnection Found(int personId, DateOnly connectedOn) =>
        new(personId, $"Person {personId}", Company: null, OutreachStatus.RequestSent, connectedOn);

    #endregion
}
