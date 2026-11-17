using Prospector.Domain.Companies;

namespace Prospector.Application.Companies;

/// <summary>
/// Finds a company by name, or registers it when it is new.
/// </summary>
public sealed class CompanyDirectory(ICompanyRepository companies, TimeProvider clock)
{
    public async Task<Company> FindOrCreateAsync(string name, CancellationToken cancellationToken)
    {
        var existing = await companies.FindByNameAsync(name.Trim(), cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var company = Company.Create(name, clock.GetUtcNow());
        companies.Add(company);
        return company;
    }
}
