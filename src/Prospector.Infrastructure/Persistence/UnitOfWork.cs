using Prospector.Application.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence;

internal sealed class UnitOfWork(ProspectorDbContext db) : IUnitOfWork
{
    private const int SqliteConstraintUnique = 2067;
    private const int SqliteConstraintPrimaryKey = 1555;
    private const string ConflictMessage = "Another session saved the same data first. Reload the state and retry.";

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException e)
        {
            // A row this session read was changed by another one before the save (see RowVersion).
            throw new ConflictException(ConflictMessage, e);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique or SqliteConstraintPrimaryKey })
        {
            throw new ConflictException(ConflictMessage, e);
        }
    }
}
