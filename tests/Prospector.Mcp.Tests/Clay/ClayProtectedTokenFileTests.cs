using Microsoft.AspNetCore.DataProtection;
using ModelContextProtocol.Authentication;
using Prospector.Mcp.Clay;

namespace Prospector.Mcp.Tests.Clay;

public sealed class ClayProtectedTokenFileTests : IDisposable
{
    [Fact]
    public async Task Given_StoredTokens_When_GetTokensAsync_Then_RoundTripsTokensAndLeavesNoTempFile()
    {
        var store = CreateStore();
        var tokens = CreateTokens("access-1", "refresh-1");

        await store.StoreTokensAsync(tokens, CancellationToken.None);
        var loaded = await store.GetTokensAsync(CancellationToken.None);

        store.HasFiles.ShouldBeTrue();
        File.Exists(Path.Combine(_directory.FullName, "tokens.dat.tmp")).ShouldBeFalse();
        loaded.ShouldNotBeNull();
        loaded.AccessToken.ShouldBe("access-1");
        loaded.RefreshToken.ShouldBe("refresh-1");
        loaded.TokenType.ShouldBe("Bearer");
        loaded.ExpiresIn.ShouldBe(3600);
        loaded.ClientId.ShouldBe("client-1");
        loaded.ClientSecret.ShouldBe("secret-1");
    }

    [Fact]
    public async Task Given_NoTokenFile_When_GetTokensAsync_Then_ReturnsNull()
    {
        var store = CreateStore();

        var loaded = await store.GetTokensAsync(CancellationToken.None);

        store.HasFiles.ShouldBeFalse();
        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task Given_CorruptTokenFile_When_GetTokensAsync_Then_ReturnsNull()
    {
        var store = CreateStore();
        await File.WriteAllBytesAsync(Path.Combine(_directory.FullName, "tokens.dat"), [1, 2, 3, 4]);

        var loaded = await store.GetTokensAsync(CancellationToken.None);

        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task Given_ProtectedInvalidJson_When_GetTokensAsync_Then_ReturnsNull()
    {
        var store = CreateStore();
        var protector = DataProtectionProvider.Create(_directory, _ => { }).CreateProtector(CredentialName);
        await File.WriteAllBytesAsync(Path.Combine(_directory.FullName, "tokens.dat"), protector.Protect("not-json"u8.ToArray()));

        var loaded = await store.GetTokensAsync(CancellationToken.None);

        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task Given_ExistingFiles_When_DeleteFiles_Then_RemovesTokenAndTemporaryFiles()
    {
        var store = CreateStore();
        await store.StoreTokensAsync(CreateTokens("access-1", "refresh-1"), CancellationToken.None);
        await File.WriteAllBytesAsync(Path.Combine(_directory.FullName, "tokens.dat.tmp"), [9]);

        store.DeleteFiles();

        store.HasFiles.ShouldBeFalse();
    }

    public void Dispose()
    {
        if (_directory.Exists)
        {
            _directory.Delete(recursive: true);
        }
    }

    #region Initialization

    private const string CredentialName = "Prospector.Tests.Clay.OAuthTokens";
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("prospector-clay-tokens-");

    #endregion

    #region Helpers

    private ClayProtectedTokenFile CreateStore() => new(_directory, CredentialName, _ => { });

    private static TokenContainer CreateTokens(string accessToken, string refreshToken) => new()
    {
        AccessToken = accessToken,
        RefreshToken = refreshToken,
        TokenType = "Bearer",
        ExpiresIn = 3600,
        ObtainedAt = DateTimeOffset.UnixEpoch.AddDays(1),
        ClientId = "client-1",
        ClientSecret = "secret-1",
    };

    #endregion
}
