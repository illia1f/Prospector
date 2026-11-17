using Prospector.Application.Common;
using Prospector.Domain.Prospects;

namespace Prospector.Application.Prospects;

/// <summary>
/// Records a "no" for a prospect. The row stays, so later searches skip them.
/// </summary>
public sealed class RejectProspect(IProspectRepository prospects, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(int prospectId, RejectScope scope, string? note, CancellationToken cancellationToken)
    {
        var prospect = await prospects.FindAsync(prospectId, cancellationToken) ?? throw NotFoundException.Create("Prospect", prospectId);
        prospect.Reject(scope, note, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
