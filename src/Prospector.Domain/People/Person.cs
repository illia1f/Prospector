using Prospector.Domain.Companies;

namespace Prospector.Domain.People;

/// <summary>
/// Someone in my network: an accepted contact with one or more platform profiles.
/// </summary>
public sealed class Person
{
    private readonly List<Profile> _profiles = [];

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

    public static Person Create(string name, string? title, Company? company, string? location, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A person needs a name.");
        }

        return new Person
        {
            Name = name.Trim(),
            Title = title?.Trim(),
            Company = company,
            Location = location?.Trim(),
            CreatedAt = createdAt,
        };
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
