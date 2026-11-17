namespace Prospector.Application.Common;

/// <summary>
/// Commits everything a use case changed, in one transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="ConflictException">
    /// Another session saved conflicting data first.
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
