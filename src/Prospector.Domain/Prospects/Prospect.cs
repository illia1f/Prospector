using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Domain.Prospects;

/// <summary>
/// A discovered person waiting for triage. Agents create and score prospects;
/// only I accept, reject or snooze them (the MCP server exposes no decision tools).
/// </summary>
public sealed class Prospect
{
    public const int MinScore = 0;
    public const int MaxScore = 10;

    private Prospect()
    {
    }

    public int Id { get; private set; }

    public ProfileKey Key { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Title { get; private set; }

    public string? CompanyName { get; private set; }

    public string? Location { get; private set; }

    public string? ProfileUrl { get; private set; }

    /// <summary>
    /// The record's id on <see cref="Source"/>.
    /// </summary>
    public string? ExternalId { get; private set; }

    public PlatformId Source { get; private set; } = null!;

    public int? TargetJobId { get; private set; }

    public ProspectStatus Status { get; private set; }

    public int? Score { get; private set; }

    public string? ScoreReasons { get; private set; }

    public RejectScope? RejectScope { get; private set; }

    public string? DecisionNote { get; private set; }

    public DateTimeOffset? SnoozedUntil { get; private set; }

    public DateTimeOffset DiscoveredAt { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public int? PersonId { get; private set; }

    public Person? Person { get; private set; }

    private bool IsOpen => Status is ProspectStatus.New or ProspectStatus.Evaluated or ProspectStatus.Snoozed;

    public static Prospect Discover(ProfileKey key, ProspectProfile profile, PlatformId source, int? targetJobId, DateTimeOffset discoveredAt)
    {
        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            throw new DomainException($"Prospect {key} has no name.");
        }

        return new Prospect
        {
            Key = key,
            Name = profile.Name.Trim(),
            Title = TrimToNull(profile.Title),
            CompanyName = TrimToNull(profile.CompanyName),
            Location = TrimToNull(profile.Location),
            ProfileUrl = TrimToNull(profile.ProfileUrl),
            ExternalId = TrimToNull(profile.ExternalId),
            Source = source,
            TargetJobId = targetJobId,
            Status = ProspectStatus.New,
            DiscoveredAt = discoveredAt,
        };
    }

    public void Evaluate(int score, string reasons)
    {
        if (Status is not (ProspectStatus.New or ProspectStatus.Evaluated))
        {
            throw new DomainException($"Prospect {Id} is {Status}; only New or Evaluated prospects can be scored.");
        }

        if (score is < MinScore or > MaxScore)
        {
            throw new DomainException($"Score must be between {MinScore} and {MaxScore}, got {score}.");
        }

        Score = score;
        ScoreReasons = reasons.Trim();
        Status = ProspectStatus.Evaluated;
    }

    public void Accept(Person person, DateTimeOffset decidedAt)
    {
        EnsureOpen();
        Person = person;
        Status = ProspectStatus.Accepted;
        DecidedAt = decidedAt;
    }

    public void Reject(RejectScope scope, string? note, DateTimeOffset decidedAt)
    {
        EnsureOpen();
        RejectScope = scope;
        DecisionNote = note?.Trim();
        Status = ProspectStatus.Rejected;
        DecidedAt = decidedAt;
    }

    public void Snooze(DateTimeOffset until, DateTimeOffset decidedAt)
    {
        EnsureOpen();
        if (until <= decidedAt)
        {
            throw new DomainException("A snooze must end in the future.");
        }

        SnoozedUntil = until;
        Status = ProspectStatus.Snoozed;
        DecidedAt = decidedAt;
    }

    /// <summary>
    /// Throws when the prospect is already accepted or rejected. Call it before preparing anything a decision needs.
    /// </summary>
    public void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new DomainException($"Prospect {Id} is already {Status}.");
        }
    }

    // Sources send "" for a detail they don't have; stored as missing so "has a company" is one check everywhere.
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
