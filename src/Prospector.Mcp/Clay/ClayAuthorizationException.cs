using ModelContextProtocol;

namespace Prospector.Mcp.Clay;

internal sealed class ClayAuthorizationException(string message, Exception? innerException = null)
    : McpProtocolException(message, innerException);
