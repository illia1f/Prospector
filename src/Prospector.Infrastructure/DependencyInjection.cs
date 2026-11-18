using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Application.JobApplications;
using Prospector.Application.People;
using Prospector.Application.Prospects;
using Prospector.Application.Searches;
using Prospector.Infrastructure.Persistence;
using Prospector.Infrastructure.Persistence.Queries;
using Prospector.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Prospector.Infrastructure;

public static class DependencyInjection
{
    private const int BusyTimeoutSeconds = 30;

    /// <summary>
    /// Registers the database, every port implementation and the clock. Reads the <c>Database</c> section.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration) =>
        services.AddInfrastructure(configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions());

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, DatabaseOptions database)
    {
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(database));
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<ProspectorDbContext>(options => options.UseSqlite(BuildConnectionString(database)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IProspectRepository, ProspectRepository>();
        services.AddScoped<IProfileKeyLookup, ProfileKeyLookup>();
        services.AddScoped<ISearchRepository, SearchRepository>();
        services.AddScoped<IJobApplicationRepository, JobApplicationRepository>();

        services.AddScoped<IProspectQueries, ProspectQueries>();
        services.AddScoped<IPeopleQueries, PeopleQueries>();
        services.AddScoped<IJobApplicationQueries, JobApplicationQueries>();

        services.AddScoped<DatabaseInitializer>();
        return services;
    }

    /// <summary>
    /// Backs up, migrates and configures the database. Call once at startup, before serving requests.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
    }

    private static string BuildConnectionString(DatabaseOptions database) => new SqliteConnectionStringBuilder
    {
        DataSource = RepositoryRoot.Resolve(database.FilePath),
        DefaultTimeout = BusyTimeoutSeconds, // waits for a lock held by the other app instead of failing with "database is locked"
        ForeignKeys = true,
    }.ToString();
}
