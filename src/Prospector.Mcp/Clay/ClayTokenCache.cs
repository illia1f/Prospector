using ModelContextProtocol.Authentication;

namespace Prospector.Mcp.Clay;

internal sealed class ClayTokenCache(ITokenCache storage, ClayFileLock acquisitionLock, ClayFileLock ioLock) : IClayTokenStore
{
    public async ValueTask<IDisposable> AcquireTokenLeaseAsync(CancellationToken cancellationToken) =>
        await acquisitionLock.AcquireAsync(cancellationToken);

    public async ValueTask<TokenContainer?> GetTokensAsync(CancellationToken cancellationToken)
    {
        using var lease = await ioLock.AcquireAsync(cancellationToken);
        return await storage.GetTokensAsync(cancellationToken);
    }

    public async ValueTask StoreTokensAsync(TokenContainer tokens, CancellationToken cancellationToken)
    {
        // A cancelled tool request must still save a replacement refresh token already issued by Clay.
        using var lease = await ioLock.AcquireAsync(CancellationToken.None);
        await storage.StoreTokensAsync(tokens, CancellationToken.None);
    }
}
