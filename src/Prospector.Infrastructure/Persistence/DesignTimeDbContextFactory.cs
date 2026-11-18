using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef migrations add</c> build the model without starting a host. Never opens the connection.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ProspectorDbContext>
{
    public ProspectorDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ProspectorDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
