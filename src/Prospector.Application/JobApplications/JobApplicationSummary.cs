using Prospector.Domain.JobApplications;

namespace Prospector.Application.JobApplications;

public sealed record JobApplicationSummary(
    int Id,
    string Company,
    string Title,
    string? Url,
    JobApplicationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? AppliedAt,
    DateTimeOffset LastChangedAt);
