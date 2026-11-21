using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Application.People;
using Prospector.Application.Prospects;
using Prospector.Domain;
using Prospector.Domain.Companies;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;

namespace Prospector.Application.Tests.Prospects;

public sealed class AcceptProspectTests
{
    [Fact]
    public async Task Given_OpenProspect_When_HandleAsync_Then_AddsThePersonWithTheirProfile()
    {
        var prospect = NewProspect(company: "Monzo");

        await Handler(prospect).HandleAsync(ProspectId, CancellationToken.None);

        var person = _people.Added.ShouldHaveSingleItem();
        person.Name.ShouldBe("Jane Doe");
        person.Profiles.ShouldHaveSingleItem().Key.ShouldBe(prospect.Key);
        prospect.Status.ShouldBe(ProspectStatus.Accepted);
    }

    [Fact]
    public async Task Given_ProspectAtNewCompany_When_HandleAsync_Then_RegistersTheCompany()
    {
        await Handler(NewProspect(company: "Monzo")).HandleAsync(ProspectId, CancellationToken.None);

        _companies.Added.ShouldHaveSingleItem().Name.ShouldBe("Monzo");
        _people.Added.ShouldHaveSingleItem().Company.ShouldBeSameAs(_companies.Added[0]);
    }

    [Fact]
    public async Task Given_ProspectAtKnownCompany_When_HandleAsync_Then_ReusesTheCompany()
    {
        var monzo = Company.Create("Monzo", Now);
        _companies.Existing.Add(monzo);

        await Handler(NewProspect(company: "monzo")).HandleAsync(ProspectId, CancellationToken.None);

        _companies.Added.ShouldBeEmpty();
        _people.Added.ShouldHaveSingleItem().Company.ShouldBeSameAs(monzo);
    }

    [Fact]
    public async Task Given_ProspectWithBlankCompany_When_HandleAsync_Then_AddsThePersonWithoutACompany()
    {
        await Handler(NewProspect(company: "  ")).HandleAsync(ProspectId, CancellationToken.None);

        _companies.Added.ShouldBeEmpty();
        _people.Added.ShouldHaveSingleItem().Company.ShouldBeNull();
    }

    [Fact]
    public async Task Given_AlreadyDecidedProspect_When_HandleAsync_Then_AddsNothing()
    {
        var prospect = NewProspect(company: "Monzo");
        prospect.Reject(RejectScope.Person, note: null, Now);

        await Should.ThrowAsync<DomainException>(() => Handler(prospect).HandleAsync(ProspectId, CancellationToken.None));

        _people.Added.ShouldBeEmpty();
        _companies.Added.ShouldBeEmpty();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_UnknownProspect_When_HandleAsync_Then_Throws()
    {
        await Should.ThrowAsync<NotFoundException>(() => Handler(prospect: null).HandleAsync(ProspectId, CancellationToken.None));
    }

    #region Initialization

    private const int ProspectId = 7;
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeCompanies _companies = new();
    private readonly FakePeople _people = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    #endregion

    #region Helpers

    private AcceptProspect Handler(Prospect? prospect)
    {
        var prospects = Substitute.For<IProspectRepository>();
        prospects.FindAsync(ProspectId, Arg.Any<CancellationToken>()).Returns(prospect);
        var clock = new FixedTimeProvider(Now);
        return new AcceptProspect(prospects, new CompanyDirectory(_companies, clock), _people, _unitOfWork, clock);
    }

    private static Prospect NewProspect(string? company) => Prospect.Discover(
        ProfileKey.Create(PlatformId.From("linkedin"), "jane"),
        new ProspectProfile("Jane Doe", "EM", company, "London", "linkedin.com/in/jane", ExternalId: null),
        PlatformId.From("clay"),
        targetJobId: null,
        Now);

    // Fakes, not substitutes: each keeps what the handler stored so the assertions can read it back.
    private sealed class FakeCompanies : ICompanyRepository
    {
        public List<Company> Existing { get; } = [];

        public List<Company> Added { get; } = [];

        public Task<Company?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
            Task.FromResult(Existing.Concat(Added).SingleOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)));

        public void Add(Company company) => Added.Add(company);
    }

    private sealed class FakePeople : IPersonRepository
    {
        public List<Person> Added { get; } = [];

        public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(Added.SingleOrDefault(p => p.Id == id));

        public void Add(Person person) => Added.Add(person);
    }

    #endregion
}
