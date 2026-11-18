namespace Prospector.Application.JobApplications;

public sealed record TrackJobCommand(string CompanyName, string Title, string? Url, string? Location);
