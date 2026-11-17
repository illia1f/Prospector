using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Application.People;
using Prospector.Domain.People;

namespace Prospector.Application.Prospects;

/// <summary>
/// Turns a prospect into a person in my network, with their profile and company.
/// </summary>
public sealed class AcceptProspect(
    IProspectRepository prospects,
    CompanyDirectory companies,
    IPersonRepository people,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <returns>
    /// The new person's id.
    /// </returns>
    public async Task<int> HandleAsync(int prospectId, CancellationToken cancellationToken)
    {
        var prospect = await prospects.FindAsync(prospectId, cancellationToken) ?? throw NotFoundException.Create("Prospect", prospectId);
        // Checked before anything is added: a company or person added for a refused decision would be saved by the next action.
        prospect.EnsureOpen();
        var now = clock.GetUtcNow();
        var company = prospect.CompanyName is null ? null : await companies.FindOrCreateAsync(prospect.CompanyName, cancellationToken);

        var person = Person.Create(prospect.Name, prospect.Title, company, prospect.Location, now);
        person.AddProfile(prospect.Key, prospect.ProfileUrl, now);
        people.Add(person);
        prospect.Accept(person, now);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return person.Id;
    }
}
