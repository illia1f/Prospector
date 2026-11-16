namespace Prospector.Domain.Prospects;

/// <summary>
/// Triage state of a discovered person. Stored as text.
/// </summary>
public enum ProspectStatus
{
    /// <summary>
    /// Discovered, not scored yet.
    /// </summary>
    New,

    /// <summary>
    /// Scored by the evaluator, waiting for my decision.
    /// </summary>
    Evaluated,

    /// <summary>
    /// I accepted them; they are now a <see cref="People.Person"/>.
    /// </summary>
    Accepted,

    /// <summary>
    /// I said no. Kept so future searches skip them.
    /// </summary>
    Rejected,

    /// <summary>
    /// Hidden until <see cref="Prospect.SnoozedUntil"/>.
    /// </summary>
    Snoozed,
}
