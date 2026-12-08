using ModelContextProtocol.Authentication;

namespace Prospector.Mcp.Clay;

internal interface IClayTokenStore : ITokenCache
{
    ValueTask<IDisposable> AcquireTokenLeaseAsync(CancellationToken cancellationToken);
}
