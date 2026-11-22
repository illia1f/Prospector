using Prospector.Application.Prospects;
using Prospector.Domain.People;

namespace Prospector.Application.People;

/// <summary>
/// Compares a platform's list of my connections with my network: who in it I turn out to be connected to, though
/// their outreach status doesn't say so yet, and who in the list is new to me. It changes nothing;
/// <see cref="ConfirmConnections"/> records what I confirm.
/// </summary>
public sealed class FindNewConnections(IPeopleQueries people, IProfileKeyLookup knownProfiles)
{
    public async Task<NewConnections> HandleAsync(IReadOnlyCollection<ReportedConnection> reported, CancellationToken cancellationToken)
    {
        // A profile listed twice keeps its first entry.
        var listed = reported.DistinctBy(connection => connection.Profile).ToList();
        var connectedOn = listed.ToDictionary(
            connection => connection.Profile.Value, connection => connection.ConnectedOn, StringComparer.Ordinal);

        var notConnectedYet = await people.FindByOutreachAsync(OutreachProgress.BeforeConnected, cancellationToken);
        var found = new List<NewConnection>();
        var requestsStillWaiting = 0;
        foreach (var person in notConnectedYet)
        {
            var match = person.Profiles.FirstOrDefault(profile => connectedOn.ContainsKey(profile.Key));
            if (match is not null)
            {
                found.Add(new NewConnection(person.Id, person.Name, person.Company, person.Outreach, connectedOn[match.Key]));
            }
            else if (person.Outreach == OutreachStatus.RequestSent)
            {
                requestsStillWaiting++;
            }
        }

        // A profile known as a prospect is not new: whether a prospect joins my network is decided in triage.
        var known = await knownProfiles.FindKnownAsync([.. listed.Select(connection => connection.Profile)], cancellationToken);
        var unknown = listed.Where(connection => !known.Contains(connection.Profile)).ToList();
        var newcomers = unknown
            .Where(connection => connection.Name is not null)
            .OrderBy(connection => connection.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new NewConnections(found, newcomers, requestsStillWaiting, unknown.Count - newcomers.Count);
    }
}
