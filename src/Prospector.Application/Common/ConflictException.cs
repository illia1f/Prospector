namespace Prospector.Application.Common;

/// <summary>
/// Another session saved the same data first (e.g. the same search page). Reload state and retry.
/// </summary>
public sealed class ConflictException(string message, Exception? innerException = null) : Exception(message, innerException);
