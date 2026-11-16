using Prospector.Domain.Companies;

namespace Prospector.Domain.Jobs;

/// <summary>
/// A job posting I am interested in.
/// </summary>
public sealed class Job
{
    private Job()
    {
    }

    public int Id { get; private set; }

    public int CompanyId { get; private set; }

    public Company Company { get; private set; } = null!;

    public string Title { get; private set; } = null!;

    public string? Url { get; private set; }

    public string? Location { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Job Create(Company company, string title, string? url, string? location, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A job needs a title.");
        }

        return new Job
        {
            Company = company,
            Title = title.Trim(),
            Url = url?.Trim(),
            Location = location?.Trim(),
            CreatedAt = createdAt,
        };
    }
}
