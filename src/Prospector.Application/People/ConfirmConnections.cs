using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Application.Prospects;
using Prospector.Domain.Companies;
using Prospector.Domain.People;

namespace Prospector.Application.People;

/// <summary>
/// Records the connections I confirmed after <see cref="FindNewConnections"/> found them: people in my network become
/// connected (rules: <see cref="Person.ConfirmConnection"/>), and newcomers join it already connected. All of them or
/// none: nothing is saved when one of the people is connected or further by now, or a newcomer has become a person or
/// a prospect, and the list has to be compared again.
/// </summary>
public sealed class ConfirmConnections(
    IPersonRepository people,
    CompanyDirectory companies,
    IProfileKeyLookup knownProfiles,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task HandleAsync(
        IReadOnlyCollection<NewConnection> connections,
        IReadOnlyCollection<ReportedConnection> newcomers,
        CancellationToken cancellationToken)
    {
        // Checked before anyone is changed. Adding someone who is a prospect by now would leave that prospect
        // impossible to accept: its profile key would already be a person's.
        await EnsureStillNewAsync(newcomers, cancellationToken);

        var now = clock.GetUtcNow();
        foreach (var connection in connections)
        {
            var person = await people.FindAsync(connection.PersonId, cancellationToken)
                ?? throw NotFoundException.Create("Person", connection.PersonId);
            person.ConfirmConnection(connection.ConnectedOn, now);
        }

        var employers = await FindEmployersAsync(newcomers, cancellationToken);
        foreach (var newcomer in newcomers)
        {
            var employer = newcomer.Company is null ? null : employers[newcomer.Company];
            var person = Person.CreateConnected(newcomer.Name ?? string.Empty, newcomer.Title, employer, newcomer.ConnectedOn, now);
            person.AddProfile(newcomer.Profile, newcomer.ProfileUrl, now);
            people.Add(person);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureStillNewAsync(IReadOnlyCollection<ReportedConnection> newcomers, CancellationToken cancellationToken)
    {
        var known = await knownProfiles.FindKnownAsync([.. newcomers.Select(newcomer => newcomer.Profile)], cancellationToken);
        if (newcomers.FirstOrDefault(newcomer => known.Contains(newcomer.Profile)) is { } noLongerNew)
        {
            throw new ConflictException($"{noLongerNew.Name ?? noLongerNew.Profile.Value} is already in your network or a prospect.");
        }
    }

    // Each company is asked for once. The directory only finds saved companies, so asking again for one it has just
    // registered would register it twice, and the save would fail on the duplicate name.
    private async Task<Dictionary<string, Company>> FindEmployersAsync(
        IReadOnlyCollection<ReportedConnection> newcomers, CancellationToken cancellationToken)
    {
        var employers = new Dictionary<string, Company>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in newcomers.Select(newcomer => newcomer.Company).OfType<string>())
        {
            if (!employers.ContainsKey(name))
            {
                employers[name] = await companies.FindOrCreateAsync(name, cancellationToken);
            }
        }

        return employers;
    }
}
