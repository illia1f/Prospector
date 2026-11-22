namespace Prospector.Domain.People;

/// <summary>
/// How far I got in reaching out to a person. Stored as text. I set it in the viewer, one person at a time or from a
/// list of my connections I import; agents never contact anyone.
/// </summary>
public enum OutreachStatus
{
    /// <summary>
    /// In my network list, but I haven't reached out yet.
    /// </summary>
    NotContacted,

    /// <summary>
    /// I sent a connection request; they haven't accepted it yet.
    /// </summary>
    RequestSent,

    /// <summary>
    /// We are connected; I haven't messaged them yet.
    /// </summary>
    Connected,

    /// <summary>
    /// I sent a message and am waiting for an answer.
    /// </summary>
    Messaged,

    /// <summary>
    /// They answered my message.
    /// </summary>
    Replied,
}
