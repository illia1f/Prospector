using ModelContextProtocol;

namespace Prospector.Mcp.Clay;

internal sealed class ClayCredentialStoreAccessException(string message, Exception? innerException = null)
    : McpProtocolException(message, innerException);
