namespace Prospector.Domain.Prospects;

/// <summary>
/// How broad a rejection was meant to be: never this person, or only for one company or job.
/// Recorded only: every rejection is permanent today, because a profile is a prospect once and searches skip known profiles.
/// </summary>
public enum RejectScope
{
    Person,
    Company,
    Job,
}
