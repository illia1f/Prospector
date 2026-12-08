using ModelContextProtocol.Authentication;
using Prospector.Mcp.Clay;

namespace Prospector.Mcp.Tests.Clay;

public sealed class ClayLegacyTokenMigrationTests : IDisposable
{
    [Fact]
    public async Task Given_LegacyTokensAndEmptyCurrentStore_When_MigrateAsync_Then_CopiesTokensAndDeletesLegacyFiles()
    {
        var legacy = CreateLegacyFile();
        await legacy.StoreTokensAsync(CreateTokens("legacy-access", "legacy-refresh"), CancellationToken.None);
        var current = new FakeTokenCache();
        var migration = new ClayLegacyTokenMigration(legacy, current);

        await migration.MigrateAsync(CancellationToken.None);

        var migrated = await current.GetTokensAsync(CancellationToken.None);
        migrated.ShouldNotBeNull();
        migrated.AccessToken.ShouldBe("legacy-access");
        migrated.RefreshToken.ShouldBe("legacy-refresh");
        legacy.HasFiles.ShouldBeFalse();
    }

    [Fact]
    public async Task Given_LegacyAndCurrentTokensBothExist_When_MigrateAsync_Then_KeepsCurrentTokensAndDeletesLegacyFiles()
    {
        var legacy = CreateLegacyFile();
        await legacy.StoreTokensAsync(CreateTokens("legacy-access", "legacy-refresh"), CancellationToken.None);
        var current = new FakeTokenCache();
        await current.StoreTokensAsync(CreateTokens("current-access", "current-refresh"), CancellationToken.None);
        var migration = new ClayLegacyTokenMigration(legacy, current);

        await migration.MigrateAsync(CancellationToken.None);

        var loaded = await current.GetTokensAsync(CancellationToken.None);
        loaded.ShouldNotBeNull();
        loaded.AccessToken.ShouldBe("current-access");
        legacy.HasFiles.ShouldBeFalse();
    }

    [Fact]
    public async Task Given_CorruptLegacyFileAndEmptyCurrentStore_When_MigrateAsync_Then_LeavesCurrentStoreEmpty()
    {
        var legacy = CreateLegacyFile();
        await File.WriteAllBytesAsync(Path.Combine(_directory.FullName, "tokens.dat"), [1, 2, 3]);
        var current = new FakeTokenCache();
        var migration = new ClayLegacyTokenMigration(legacy, current);

        await migration.MigrateAsync(CancellationToken.None);

        (await current.GetTokensAsync(CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task Given_NoLegacyFiles_When_MigrateAsync_Then_DoesNotQueryCurrentStore()
    {
        var legacy = CreateLegacyFile();
        var current = new FakeTokenCache();
        var migration = new ClayLegacyTokenMigration(legacy, current);

        await migration.MigrateAsync(CancellationToken.None);

        current.GetCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Given_LegacyFilesRemaining_When_StoreTokensAsync_Then_StoresInCurrentAndDeletesLegacyFiles()
    {
        var legacy = CreateLegacyFile();
        await File.WriteAllBytesAsync(Path.Combine(_directory.FullName, "tokens.dat"), [1, 2, 3]);
        var current = new FakeTokenCache();
        var migration = new ClayLegacyTokenMigration(legacy, current);

        await migration.StoreTokensAsync(CreateTokens("fresh-access", "fresh-refresh"), CancellationToken.None);

        var loaded = await migration.GetTokensAsync(CancellationToken.None);
        loaded.ShouldNotBeNull();
        loaded.AccessToken.ShouldBe("fresh-access");
        legacy.HasFiles.ShouldBeFalse();
    }

    public void Dispose()
    {
        if (_directory.Exists)
        {
            _directory.Delete(recursive: true);
        }
    }

    #region Initialization

    private const string CredentialName = "Prospector.Tests.Clay.Migration";
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("prospector-clay-migration-");

    #endregion

    #region Helpers

    private ClayProtectedTokenFile CreateLegacyFile() => new(_directory, CredentialName, _ => { });

    private static TokenContainer CreateTokens(string accessToken, string refreshToken) => new()
    {
        AccessToken = accessToken,
        RefreshToken = refreshToken,
        TokenType = "Bearer",
        ExpiresIn = 3600,
        ObtainedAt = DateTimeOffset.UnixEpoch.AddDays(1),
    };

    private sealed class FakeTokenCache : ITokenCache
    {
        private TokenContainer? _tokens;

        public int GetCalls { get; private set; }

        public ValueTask<TokenContainer?> GetTokensAsync(CancellationToken cancellationToken)
        {
            GetCalls++;
            return ValueTask.FromResult(_tokens);
        }

        public ValueTask StoreTokensAsync(TokenContainer tokens, CancellationToken cancellationToken)
        {
            _tokens = tokens;
            return ValueTask.CompletedTask;
        }
    }

    #endregion
}
