namespace Prospector.Domain.Companies;

/// <summary>
/// An employer: where people work and where jobs are posted. Names are unique, case-insensitively.
/// </summary>
public sealed class Company
{
    private Company()
    {
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public static Company Create(string name, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A company needs a name.");
        }

        return new Company { Name = name.Trim(), CreatedAt = createdAt };
    }
}
