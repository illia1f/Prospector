using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Authentication;

namespace Prospector.Mcp.Clay;

internal sealed class ClayNativeTokenStore(Func<CancellationToken, string?> read, Action<byte[]> write) : ITokenCache
{
    public ValueTask<TokenContainer?> GetTokensAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var json = read(cancellationToken);
        try
        {
            return ValueTask.FromResult(json is null ? null : JsonSerializer.Deserialize<TokenContainer>(json));
        }
        catch (JsonException)
        {
            return ValueTask.FromResult<TokenContainer?>(null);
        }
    }

    public ValueTask StoreTokensAsync(TokenContainer tokens, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var json = JsonSerializer.SerializeToUtf8Bytes(tokens);
        try
        {
            write(json);
            return ValueTask.CompletedTask;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(json);
        }
    }
}
