using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Optimistic concurrency for rows that two apps change (the MCP server and the viewer): a counter that every update
/// raises and checks. SQLite has no automatic row version, so the context raises it before each save.
/// It is a shadow column: the domain types don't know about it.
/// </summary>
internal static class RowVersion
{
    private const string PropertyName = "Version";

    /// <summary>
    /// Makes updates to this entity fail when another session changed the row first.
    /// </summary>
    public static void HasRowVersion<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class =>
        builder.Property<int>(PropertyName).IsConcurrencyToken();

    /// <summary>
    /// Raises the version of every modified row that has one. Repeating it before a retried save is harmless.
    /// </summary>
    public static void Raise(ChangeTracker changeTracker)
    {
        foreach (var entry in changeTracker.Entries())
        {
            if (entry.State == EntityState.Modified && entry.Metadata.FindProperty(PropertyName) is not null)
            {
                var version = entry.Property(PropertyName);
                version.CurrentValue = (int)version.OriginalValue! + 1;
            }
        }
    }
}
