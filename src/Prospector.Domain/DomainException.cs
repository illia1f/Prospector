namespace Prospector.Domain;

/// <summary>
/// Thrown when an operation would break a business rule.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
