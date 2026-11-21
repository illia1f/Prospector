using Prospector.Domain.Companies;

namespace Prospector.Domain.People;

/// <summary>
/// Someone in my network: an accepted contact with one or more platform profiles, and how far I got in reaching out.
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
    /// When <see cref="Outreach"/> last changed; the date I was added when it never did.
    /// </summary>
    public DateTimeOffset OutreachChangedAt => _outreachHistory.Count > 0 ? _outreachHistory.Max(c => c.ChangedAt) : CreatedAt;

    public static Person Create(string name, string? title, Company? company, string? location, DateTimeOffset createdAt)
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
            Outreach = OutreachStatus.NotContacted,
        };
        person._outreachHistory.Add(OutreachChange.Create(OutreachStatus.NotContacted, createdAt));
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

    public void AddProfile(ProfileKey key, string? url, DateTimeOffset addedAt)
    {
        if (_profiles.Any(p => p.Key == key))
        {
            throw new DomainException($"{Name} already has the profile {key}.");
        }

        _profiles.Add(Profile.Create(key, url, addedAt));
    }
}
