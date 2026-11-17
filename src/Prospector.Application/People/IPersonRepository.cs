using Prospector.Domain.People;

namespace Prospector.Application.People;

public interface IPersonRepository
{
    void Add(Person person);
}
