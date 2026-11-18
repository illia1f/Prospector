using Prospector.Application.People;
using Prospector.Domain.People;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class PersonRepository(ProspectorDbContext db) : IPersonRepository
{
    public void Add(Person person) => db.People.Add(person);
}
