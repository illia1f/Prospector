using Prospector.Application.Companies;
using Prospector.Domain.Companies;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class CompanyRepository(ProspectorDbContext db) : ICompanyRepository
{
    // Company.Name uses the NOCASE collation, so '=' here is case-insensitive.
    public Task<Company?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
        db.Companies.SingleOrDefaultAsync(c => c.Name == name, cancellationToken);

    public void Add(Company company) => db.Companies.Add(company);
}
