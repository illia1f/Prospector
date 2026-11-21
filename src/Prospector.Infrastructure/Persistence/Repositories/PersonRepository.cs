using Prospector.Application.People;
using Prospector.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class PersonRepository(ProspectorDbContext db) : IPersonRepository
{
    public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.People.Include(p => p.OutreachHistory).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public void Add(Person person) => db.People.Add(person);
}
