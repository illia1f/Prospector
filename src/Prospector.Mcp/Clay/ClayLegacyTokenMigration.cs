using ModelContextProtocol.Authentication;

namespace Prospector.Mcp.Clay;

internal sealed class ClayLegacyTokenMigration(ClayProtectedTokenFile legacy, ITokenCache current) : ITokenCache
{
    // Called at startup with the same I/O lease used for ordinary credential reads and writes.
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if (!legacy.HasFiles)
        {
            return;
        }

        if (await current.GetTokensAsync(cancellationToken) is not null)
        {
            legacy.DeleteFiles();
        }
        else if (await legacy.GetTokensAsync(cancellationToken) is { } tokens)
        {
            await StoreTokensAsync(tokens, CancellationToken.None);
        }
    }

    public ValueTask<TokenContainer?> GetTokensAsync(CancellationToken cancellationToken) =>
        current.GetTokensAsync(cancellationToken);

    public async ValueTask StoreTokensAsync(TokenContainer tokens, CancellationToken cancellationToken)
    {
        await current.StoreTokensAsync(tokens, cancellationToken);
        legacy.DeleteFiles();
    }
}
