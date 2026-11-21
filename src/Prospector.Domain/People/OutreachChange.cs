namespace Prospector.Domain.People;

/// <summary>
/// One entry in a person's outreach history: it moved to <see cref="Status"/> at <see cref="ChangedAt"/>.
/// </summary>
public sealed class OutreachChange
{
    private OutreachChange()
    {
    }

    public int Id { get; private set; }

    public int PersonId { get; private set; }

    public OutreachStatus Status { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    internal static OutreachChange Create(OutreachStatus status, DateTimeOffset changedAt) =>
        new() { Status = status, ChangedAt = changedAt };
}
