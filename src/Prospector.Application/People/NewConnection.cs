using Prospector.Domain.People;

namespace Prospector.Application.People;

/// <summary>
/// Someone in my network a connections list shows I am connected to, though their outreach status doesn't say so yet.
/// </summary>
public sealed record NewConnection(int PersonId, string Name, string? Company, OutreachStatus Outreach, DateOnly ConnectedOn);
