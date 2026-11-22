using Prospector.Domain.Companies;

namespace Prospector.Domain.People;

/// <summary>
/// Someone in my network: a prospect I accepted or a connection I imported, with one or more platform profiles, and
/// how far I got in reaching out.
/// </summary>
public sealed class Person
{
    private readonly List<Profile> _profiles = [];
    private readonly List<OutreachChange> _outreachHistory = [];

    private Person()
    {
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Title { get; private set; }

    public int? CompanyId { get; private set; }

    public Company? Company { get; private set; }

    public string? Location { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<Profile> Profiles => _profiles;

    public OutreachStatus Outreach { get; private set; }

    /// <summary>
    /// Every outreach status this person had, oldest first. People added before outreach existed have none.
    /// </summary>
    public IReadOnlyCollection<OutreachChange> OutreachHistory => _outreachHistory;

    /// <summary>
    /// Since when they have been at <see cref="Outreach"/>: the latest entry of the history. For a connection I
    /// imported that is the day we connected, which may lie before <see cref="CreatedAt"/>. Someone without a history
    /// has been there since they were added.
    /// </summary>
    public DateTimeOffset OutreachChangedAt => _outreachHistory.Count > 0 ? _outreachHistory.Max(c => c.ChangedAt) : CreatedAt;

    public static Person Create(string name, string? title, Company? company, string? location, DateTimeOffset createdAt) =>
        Start(name, title, company, location, createdAt, OutreachStatus.NotContacted, createdAt);

    /// <summary>
    /// Adds someone I am already connected to, as a platform's list of my connections reports them. They start at
    /// Connected since the reported day, which has no time of day; a day that has not started yet counts as now.
    /// </summary>
    public static Person CreateConnected(string name, string? title, Company? company, DateOnly connectedOn, DateTimeOffset createdAt)
    {
        var reported = GetStartOf(connectedOn);
        var connectedSince = reported > createdAt ? createdAt : reported;
        return Start(name, title, company, location: null, createdAt, OutreachStatus.Connected, connectedSince);
    }

    private static Person Start(
        string name,
        string? title,
        Company? company,
        string? location,
        DateTimeOffset createdAt,
        OutreachStatus outreach,
        DateTimeOffset outreachSince)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A person needs a name.");
        }

        var person = new Person
        {
            Name = name.Trim(),
            Title = title?.Trim(),
            Company = company,
            Location = location?.Trim(),
            CreatedAt = createdAt,
            Outreach = outreach,
        };
        person._outreachHistory.Add(OutreachChange.Create(outreach, outreachSince));
        return person;
    }

    /// <summary>
    /// Records a step in reaching out. Any step may follow any other, so a misclick can be undone and a step skipped
    /// (a message sent without connecting first).
    /// </summary>
    public void ChangeOutreach(OutreachStatus status, DateTimeOffset changedAt)
    {
        if (status == Outreach)
        {
            throw new DomainException($"{Name} is already {status}.");
        }

        Outreach = status;
        _outreachHistory.Add(OutreachChange.Create(status, changedAt));
    }

    /// <summary>
    /// Records that we are connected, as a platform's list of my connections reports it. Unlike
    /// <see cref="ChangeOutreach"/> it only moves forward, from a status in <see cref="OutreachProgress.BeforeConnected"/>.
    /// Throws when they are connected or further already; nothing changes then.
    /// </summary>
    /// <param name="connectedOn">
    /// The day the list gives for the connection. It has no time of day, and may lie before the step I recorded last.
    /// </param>
    /// <param name="now">
    /// The current time. The entry is never dated later than this.
    /// </param>
    public void ConfirmConnection(DateOnly connectedOn, DateTimeOffset now)
    {
        if (!OutreachProgress.BeforeConnected.Contains(Outreach))
        {
            throw new DomainException($"{Name} is already {Outreach}.");
        }

        ChangeOutreach(OutreachStatus.Connected, GetConnectedAt(connectedOn, now));
    }

    public void AddProfile(ProfileKey key, string? url, DateTimeOffset addedAt)
    {
        if (_profiles.Any(p => p.Key == key))
        {
            throw new DomainException($"{Name} already has the profile {key}.");
        }

        _profiles.Add(Profile.Create(key, url, addedAt));
    }

    // The history stays in order and out of the future: the entry is dated the start of the reported day (UTC), but
    // no earlier than the step before it and no later than now.
    private DateTimeOffset GetConnectedAt(DateOnly connectedOn, DateTimeOffset now)
    {
        var reported = GetStartOf(connectedOn);
        var lastStepAt = OutreachChangedAt;
        if (reported < lastStepAt)
        {
            return lastStepAt;
        }

        return reported > now ? now : reported;
    }

    // A reported day has no time of day: it counts from its start, UTC.
    private static DateTimeOffset GetStartOf(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
