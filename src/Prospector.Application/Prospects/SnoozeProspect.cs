using Prospector.Application.Common;

namespace Prospector.Application.Prospects;

/// <summary>
/// Hides a prospect from triage for a while.
/// </summary>
public sealed class SnoozeProspect(IProspectRepository prospects, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(int prospectId, TimeSpan duration, CancellationToken cancellationToken)
    {
        var prospect = await prospects.FindAsync(prospectId, cancellationToken) ?? throw NotFoundException.Create("Prospect", prospectId);
        var now = clock.GetUtcNow();
        prospect.Snooze(now + duration, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
