namespace Prospector.Domain.People;

/// <summary>
/// How the outreach steps stand to each other, for rules that depend on how far I got with someone.
/// </summary>
public static class OutreachProgress
{
    /// <summary>
    /// The statuses of someone I am not known to be connected to yet. Only from these can a list of my connections
    /// move a person forward (<see cref="Person.ConfirmConnection"/>).
    /// </summary>
    public static IReadOnlyList<OutreachStatus> BeforeConnected { get; } = [OutreachStatus.NotContacted, OutreachStatus.RequestSent];
}
