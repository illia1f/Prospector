namespace Prospector.Application.Common;

/// <summary>
/// Bounds for list queries, so one call can't pull the whole database into an agent's context.
/// </summary>
public static class QueryLimits
{
    public const int Default = 50;
    public const int Max = 200;

    public static int Clamp(int requested) => Math.Clamp(requested, 1, Max);
}
