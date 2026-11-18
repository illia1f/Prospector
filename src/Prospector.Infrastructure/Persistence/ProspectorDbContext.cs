using Prospector.Domain.Companies;
using Prospector.Domain.JobApplications;
using Prospector.Domain.Jobs;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;
using Prospector.Domain.Searches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// The SQLite database. Its model (configurations + migrations) is the single source of truth for the schema.
/// </summary>
internal sealed class ProspectorDbContext(DbContextOptions<ProspectorDbContext> options) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<Profile> Profiles => Set<Profile>();

    public DbSet<Job> Jobs => Set<Job>();

    public DbSet<JobApplication> JobApplications => Set<JobApplication>();

    public DbSet<Prospect> Prospects => Set<Prospect>();

    public DbSet<Search> Searches => Set<Search>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RowVersion.Raise(ChangeTracker);
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RowVersion.Raise(ChangeTracker);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProspectorDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Text columns keep the file readable with the sqlite3 CLI. Timestamps are always UTC, so their text sorts correctly.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToStringConverter>();
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        configurationBuilder.Properties<ProfileKey>().HaveConversion<ProfileKeyConverter>();
        configurationBuilder.Properties<PlatformId>().HaveConversion<PlatformIdConverter>();
    }
}
