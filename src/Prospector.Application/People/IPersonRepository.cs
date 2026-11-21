using Prospector.Domain.People;

namespace Prospector.Application.People;

public interface IPersonRepository
{
    Task<Person?> FindAsync(int id, CancellationToken cancellationToken);

    void Add(Person person);
}
