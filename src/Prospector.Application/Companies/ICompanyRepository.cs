using Prospector.Domain.Companies;

namespace Prospector.Application.Companies;

public interface ICompanyRepository
{
    /// <summary>
    /// Case-insensitive match on the full name.
    /// </summary>
    Task<Company?> FindByNameAsync(string name, CancellationToken cancellationToken);

    void Add(Company company);
}
