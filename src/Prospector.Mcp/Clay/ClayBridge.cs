using Microsoft.AspNetCore.DataProtection;
using ModelContextProtocol.Authentication;
using ModelContextProtocol.Protocol;

namespace Prospector.Mcp.Clay;

internal static class ClayBridge
{
    public const string Name = "Prospector Clay Bridge";
    private const string CredentialName = "Prospector.Clay.OAuthTokens";
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(2);

    public static async Task<int> RunAsync(Uri endpoint)
    {
        if (endpoint is not { Scheme: "https", Host: "api.clay.com", IsDefaultPort: true, UserInfo.Length: 0 })
        {
            throw new ArgumentException("The Clay bridge requires Clay's HTTPS API endpoint.", nameof(endpoint));
        }

        var issuer = new Uri(endpoint.GetLeftPart(UriPartial.Authority));
        using var startup = new CancellationTokenSource(StartupTimeout);
        var cache = await CreateTokenCacheAsync(startup.Token);
        return await RunRelayAsync(endpoint, cache, new ClayApiHandler(issuer),
            ClayBrowserCallback.AuthorizeAsync, TimeProvider.System, startup.Token);
    }

    private static async Task<IClayTokenStore> CreateTokenCacheAsync(CancellationToken cancellationToken)
    {
        var applicationData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        if (!Path.IsPathFullyQualified(applicationData))
        {
            throw new InvalidOperationException("The current user has no local application data directory for Clay credentials.");
        }

        var directory = new DirectoryInfo(Path.Combine(applicationData, "Prospector", "Clay"));
        var acquisitionLock = new ClayFileLock(Path.Combine(directory.FullName, "tokens.lock"));
        var ioLock = new ClayFileLock(Path.Combine(directory.FullName, "tokens.io.lock"));
        if (OperatingSystem.IsWindows())
        {
            directory.Create();
            var file = ClayProtectedTokenFile.CreateForWindows(directory, CredentialName);
            return new ClayTokenCache(file, acquisitionLock, ioLock);
        }

        var native = OperatingSystem.IsMacOS()
            ? ClayMacKeychain.CreateTokenStore(CredentialName)
            : OperatingSystem.IsLinux()
                ? new ClayNativeTokenStore(token => ClayLinuxSecretService.Read(CredentialName, token),
                    data => ClayLinuxSecretService.Write(CredentialName, data))
                : throw new PlatformNotSupportedException("Clay OAuth credential storage requires Windows, macOS, or Linux.");

        const UnixFileMode PrivateDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        Directory.CreateDirectory(directory.FullName, PrivateDirectory);
        File.SetUnixFileMode(directory.FullName, PrivateDirectory);

        var legacy = new ClayProtectedTokenFile(directory, CredentialName, static builder => builder.DisableAutomaticKeyGeneration());
        var migration = new ClayLegacyTokenMigration(legacy, native);
        using var lease = await ioLock.AcquireAsync(cancellationToken);
        await migration.MigrateAsync(cancellationToken);
        return new ClayTokenCache(migration, acquisitionLock, ioLock);
    }

    internal static async Task<int> RunRelayAsync(
        Uri endpoint, IClayTokenStore cache, HttpMessageHandler apiHandler,
        Func<AuthorizationCallbackContext, CancellationToken, Task<AuthorizationResult?>> authorize,
        TimeProvider timeProvider, CancellationToken startupCancellationToken, ITransport? localTransport = null)
    {
        using var probeSender = new HttpMessageInvoker(apiHandler, disposeHandler: false);
        await using var tokenProvider = new ClayAccessTokenProvider(endpoint, cache, authorize, probeSender, timeProvider);
        using var http = new HttpClient(new ClayAuthorizationHandler(tokenProvider, apiHandler))
        {
            // Initialization has its own deadline. Tool calls use the MCP caller's cancellation token.
            Timeout = Timeout.InfiniteTimeSpan,
        };
        await using var upstream = new ClayUpstreamSession(endpoint, http, StartupTimeout);
        await upstream.ConnectAsync(startupCancellationToken);
        await ClayToolRelay.RunAsync(upstream, localTransport);
        return 0;
    }
}
