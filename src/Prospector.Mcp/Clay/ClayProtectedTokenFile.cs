using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using ModelContextProtocol.Authentication;

namespace Prospector.Mcp.Clay;

internal sealed class ClayProtectedTokenFile : ITokenCache
{
    private readonly string _tokenPath;
    private readonly string _temporaryPath;
    private readonly Lazy<IDataProtector> _protector;

    public ClayProtectedTokenFile(DirectoryInfo directory, string credentialName, Action<IDataProtectionBuilder> configureProtection)
    {
        _tokenPath = Path.Combine(directory.FullName, "tokens.dat");
        _temporaryPath = _tokenPath + ".tmp";
        _protector = new(() => DataProtectionProvider.Create(directory, configureProtection).CreateProtector(credentialName));
    }

    public bool HasFiles => File.Exists(_tokenPath) || File.Exists(_temporaryPath);

    [SupportedOSPlatform("windows")]
    public static ClayProtectedTokenFile CreateForWindows(DirectoryInfo directory, string credentialName) =>
        new(directory, credentialName, static builder => builder.ProtectKeysWithDpapi());

    public async ValueTask<TokenContainer?> GetTokensAsync(CancellationToken cancellationToken)
    {
        try
        {
            var protectedTokens = await File.ReadAllBytesAsync(_tokenPath, cancellationToken);
            var plaintext = _protector.Value.Unprotect(protectedTokens);
            try
            {
                return JsonSerializer.Deserialize<TokenContainer>(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        catch (Exception exception) when (exception is FileNotFoundException or JsonException ||
            exception is CryptographicException && exception.GetBaseException() is not (IOException or UnauthorizedAccessException))
        {
            return null;
        }
    }

    public async ValueTask StoreTokensAsync(TokenContainer tokens, CancellationToken cancellationToken)
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous | FileOptions.WriteThrough,
        };
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(tokens);
        byte[] protectedTokens;
        try
        {
            protectedTokens = _protector.Value.Protect(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }

        try
        {
            await using (var stream = new FileStream(_temporaryPath, options))
            {
                await stream.WriteAsync(protectedTokens, cancellationToken);
            }

            File.Move(_temporaryPath, _tokenPath, overwrite: true);
        }
        finally
        {
            File.Delete(_temporaryPath);
        }
    }

    public void DeleteFiles()
    {
        File.Delete(_tokenPath);
        File.Delete(_temporaryPath);
    }
}
