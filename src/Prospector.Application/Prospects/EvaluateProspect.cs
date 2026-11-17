using Prospector.Application.Common;

namespace Prospector.Application.Prospects;

/// <summary>
/// Stores the evaluator's score and reasons for one prospect.
/// </summary>
public sealed class EvaluateProspect(IProspectRepository prospects, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(int prospectId, int score, string reasons, CancellationToken cancellationToken)
    {
        var prospect = await prospects.FindAsync(prospectId, cancellationToken) ?? throw NotFoundException.Create("Prospect", prospectId);
        prospect.Evaluate(score, reasons);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
