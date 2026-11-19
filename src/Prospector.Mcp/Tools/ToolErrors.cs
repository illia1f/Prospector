using Prospector.Application.Common;
using Prospector.Domain;
using ModelContextProtocol;

namespace Prospector.Mcp.Tools;

/// <summary>
/// The SDK hides exception messages from the agent unless the exception is an <see cref="McpException"/>.
/// Expected failures (a broken rule, a conflict, a missing record) carry instructions the agent needs,
/// e.g. "reload the search state", so they are passed through. Anything else stays a generic error.
/// </summary>
internal static class ToolErrors
{
    public static async Task<T> TranslateAsync<T>(Func<Task<T>> useCase)
    {
        try
        {
            return await useCase();
        }
        catch (Exception e) when (IsExpected(e))
        {
            throw new McpException(e.Message, e);
        }
    }

    private static bool IsExpected(Exception e) => e is DomainException or ConflictException or NotFoundException;
}
