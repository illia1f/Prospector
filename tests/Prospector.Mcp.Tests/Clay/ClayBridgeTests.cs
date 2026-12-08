using System.IO.Pipelines;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using ModelContextProtocol;
using ModelContextProtocol.Authentication;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Prospector.Mcp.Clay;

namespace Prospector.Mcp.Tests.Clay;

public sealed class ClayBridgeTests
{
    [Fact]
    public async Task Given_NoCredentials_When_RunRelayAsync_Then_RegistersAndSignsInBeforeListingTools()
    {
        using var upstream = new FakeClay();
        var store = new TestTokenStore();

        await using var bridge = await StartAsync(upstream, store);
        var result = await bridge.Client.ListToolsAsync(new ListToolsRequestParams());

        result.Tools.Select(tool => tool.Name).ShouldBe([CreditSpendingTool]);
        upstream.Registrations.ShouldBe(1);
        upstream.BrowserSignIns.ShouldBe(1);
        upstream.Grants.ShouldBe(["authorization_code"]);
        (await store.GetTokensAsync(default))!.RefreshToken.ShouldBe("refresh-1");
    }

    [Fact]
    public async Task Given_ExpiredCredentialsFromPriorRun_When_RunRelayAsync_Then_RefreshesWithSavedRegistration()
    {
        using var upstream = new FakeClay();
        var firstStore = new TestTokenStore();
        await using (await StartAsync(upstream, firstStore))
        {
            upstream.AcceptedAccessToken.ShouldBe("access-1");
        }

        var saved = JsonSerializer.SerializeToUtf8Bytes(await firstStore.GetTokensAsync(default));
        var restored = JsonSerializer.Deserialize<TokenContainer>(saved)!;
        restored.ObtainedAt = DateTimeOffset.UnixEpoch;
        upstream.AcceptedAccessToken = null;
        var storeAfterRestart = new TestTokenStore();
        await storeAfterRestart.StoreTokensAsync(restored, default);

        await using var bridge = await StartAsync(upstream, storeAfterRestart);
        var result = await bridge.Client.ListToolsAsync(new ListToolsRequestParams());

        result.Tools.Count.ShouldBe(1);
        upstream.Registrations.ShouldBe(1);
        upstream.BrowserSignIns.ShouldBe(1);
        upstream.Grants.ShouldBe(["authorization_code", "refresh_token"]);
        (await storeAfterRestart.GetTokensAsync(default))!.RefreshToken.ShouldBe("refresh-2");
    }

    [Fact]
    public async Task Given_ToolCallOnExpiredSession_When_RunRelayAsync_Then_KeepsLocalConnectionAndRequiresExplicitRetry()
    {
        using var upstream = new FakeClay();
        await using var bridge = await StartAsync(upstream, new TestTokenStore());
        upstream.ExpireSession = true;

        var error = await bridge.Client.CallToolAsync(CreditSpendingTool);

        error.IsError.ShouldBe(true);
        error.Content.OfType<TextContentBlock>().Single().Text.ShouldContain("retry explicitly", Case.Sensitive);
        upstream.ToolSessions.ShouldBe(["session-1"]);
        var (firstList, secondList) = await ListConcurrentlyAsync(bridge.Client);
        firstList.Tools.Count.ShouldBe(1);
        secondList.Tools.Count.ShouldBe(1);
        upstream.Initializations.ShouldBe(2);
        upstream.ToolSessions.ShouldBe(["session-1"]);
        var retry = await bridge.Client.CallToolAsync(CreditSpendingTool);
        retry.IsError.ShouldNotBe(true);
        upstream.ToolSessions.ShouldBe(["session-1", "session-2"]);
    }

    [Fact]
    public async Task Given_ToolCallWithRejectedAccessToken_When_RunRelayAsync_Then_RefreshesWithoutResendingTheCall()
    {
        using var upstream = new FakeClay();
        await using var bridge = await StartAsync(upstream, new TestTokenStore());
        upstream.AcceptedAccessToken = null;

        var error = await bridge.Client.CallToolAsync(CreditSpendingTool);

        error.IsError.ShouldBe(true);
        error.Content.OfType<TextContentBlock>().Single().Text.ShouldContain("retry explicitly", Case.Sensitive);
        upstream.Grants.ShouldBe(["authorization_code", "refresh_token"]);
        upstream.ToolSessions.ShouldBe(["session-1"]);
        var retry = await bridge.Client.CallToolAsync(CreditSpendingTool);
        retry.IsError.ShouldNotBe(true);
        upstream.ToolSessions.ShouldBe(["session-1", "session-1"]);
    }

    [Fact]
    public async Task Given_ToolCallWithoutAResponse_When_RunRelayAsync_Then_ReportsThatCreditsMayHaveBeenSpent()
    {
        using var upstream = new FakeClay();
        await using var bridge = await StartAsync(upstream, new TestTokenStore());
        upstream.DropToolResult = true;

        var result = await bridge.Client.CallToolAsync(CreditSpendingTool);

        result.IsError.ShouldBe(true);
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        text.ShouldContain("may have spent credits", Case.Sensitive);
        text.ShouldContain("retry explicitly", Case.Sensitive);
        upstream.ToolSessions.ShouldBe(["session-1"]);
    }

    [Theory]
    [InlineData(-25308)] // errSecInteractionNotAllowed
    [InlineData(-25293)] // errSecAuthFailed
    [InlineData(-25315)] // errSecInteractionRequired
    public async Task Given_KeychainRequiresInteraction_When_RunRelayAsync_Then_ToolCallerGetsUnlockInstructions(int status)
    {
        using var upstream = new FakeClay();
        var store = new TestTokenStore();
        await using var bridge = await StartAsync(upstream, store);
        store.BeforeRead = () => ClayMacKeychain.CheckStatus(status);

        var exception = await Should.ThrowAsync<McpProtocolException>(
            () => bridge.Client.CallToolAsync(CreditSpendingTool).AsTask());

        exception.Message.ShouldContain("Unlock", Case.Sensitive);
        exception.Message.ShouldContain("Keychain Access", Case.Sensitive);
        upstream.ToolSessions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_CredentialStoreLockedMidSession_When_RunRelayAsync_Then_ToolCallerGetsUnlockInstructions()
    {
        using var upstream = new FakeClay();
        var store = new TestTokenStore();
        await using var bridge = await StartAsync(upstream, store);
        store.BeforeRead = () => throw new ClayCredentialStoreAccessException(
            "Clay could not access the Linux Secret Service. Start it and unlock the login keyring.");

        var exception = await Should.ThrowAsync<McpProtocolException>(
            () => bridge.Client.CallToolAsync(CreditSpendingTool).AsTask());

        exception.Message.ShouldContain("Linux Secret Service", Case.Sensitive);
        exception.Message.ShouldContain("unlock the login keyring", Case.Sensitive);
        upstream.ToolSessions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_TokenExpiresMidSession_When_RunRelayAsync_Then_RefreshesProactivelyBeforeSendingToolCall()
    {
        using var upstream = new FakeClay();
        var store = new TestTokenStore();
        await using var bridge = await StartAsync(upstream, store);
        await ExpireCachedTokenAsync(store);
        upstream.AcceptedAccessToken = null;

        var result = await bridge.Client.CallToolAsync(CreditSpendingTool);

        result.IsError.ShouldNotBe(true);
        upstream.Grants.ShouldBe(["authorization_code", "refresh_token"]);
        upstream.ToolSessions.ShouldBe(["session-1"]);
        upstream.ToolAuthorizationTokens.ShouldBe(["access-2"]);
    }

    [Fact]
    public async Task Given_ExpiredTokenAndTokenEndpointFailure_When_RunRelayAsync_Then_ReportsAuthorizationFailureWithoutRunningTool()
    {
        using var upstream = new FakeClay();
        var store = new TestTokenStore();
        await using var bridge = await StartAsync(upstream, store);
        await ExpireCachedTokenAsync(store);
        upstream.FailTokenEndpoint = true;

        var result = await bridge.Client.CallToolAsync(CreditSpendingTool);

        result.IsError.ShouldBe(true);
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        text.ShouldContain("authorization", Case.Sensitive);
        text.ShouldContain("did not run", Case.Sensitive);
        text.ShouldNotContain("may have spent credits", Case.Sensitive);
        upstream.ToolSessions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_RejectedTokenAndBrowserSignInTimeout_When_RunRelayAsync_Then_ReportsAuthorizationFailureWithoutCreditsWarning()
    {
        using var upstream = new FakeClay();
        await using var bridge = await StartAsync(upstream, new TestTokenStore());
        upstream.AcceptedAccessToken = null;
        upstream.RejectRefreshToken = true;
        upstream.AuthorizeOverride = (_, _) => throw new OperationCanceledException("Simulated browser sign-in timeout.");

        var result = await bridge.Client.CallToolAsync(CreditSpendingTool);

        result.IsError.ShouldBe(true);
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        text.ShouldContain("authorization", Case.Sensitive);
        text.ShouldContain("did not run", Case.Sensitive);
        text.ShouldNotContain("may have spent credits", Case.Sensitive);
        upstream.ToolSessions.ShouldBe(["session-1"]);
    }

    [Fact]
    public async Task Given_ToolCallRequiresStepUpScope_When_RunRelayAsync_Then_ReauthorizesWithoutResendingTheCall()
    {
        using var upstream = new FakeClay();
        var store = new TestTokenStore();
        await using var bridge = await StartAsync(upstream, store);
        var cached = JsonSerializer.Deserialize<TokenContainer>(
            JsonSerializer.SerializeToUtf8Bytes(await store.GetTokensAsync(default)))!;
        cached.AccessToken = "access-from-peer";
        await store.StoreTokensAsync(cached, default);
        upstream.AcceptedAccessToken = "access-from-peer";
        upstream.RequiredToolScope = "contacts:write";

        var error = await bridge.Client.CallToolAsync(CreditSpendingTool);

        error.IsError.ShouldBe(true);
        error.Content.OfType<TextContentBlock>().Single().Text.ShouldContain("retry explicitly", Case.Sensitive);
        upstream.BrowserSignIns.ShouldBe(2);
        upstream.RequestedScopes.ShouldContain("contacts:write");
        upstream.ToolSessions.ShouldBe(["session-1"]);
        var retry = await bridge.Client.CallToolAsync(CreditSpendingTool);
        retry.IsError.ShouldNotBe(true);
        upstream.ToolSessions.ShouldBe(["session-1", "session-1"]);
    }

    [Fact]
    public async Task Given_ToolCallForbiddenWithoutStepUpChallenge_When_RunRelayAsync_Then_ReportsAuthorizationRejectedWithoutReauthorizing()
    {
        using var upstream = new FakeClay();
        await using var bridge = await StartAsync(upstream, new TestTokenStore());
        upstream.ForbidToolCallWithoutChallenge = true;

        var error = await bridge.Client.CallToolAsync(CreditSpendingTool);

        error.IsError.ShouldBe(true);
        error.Content.OfType<TextContentBlock>().Single().Text.ShouldContain("rejected", Case.Sensitive);
        upstream.Grants.ShouldBe(["authorization_code"]);
        upstream.BrowserSignIns.ShouldBe(1);
    }

    #region Initialization

    private const string CreditSpendingTool = "enrich-person";
    private const string ProtocolVersion = "2025-06-18";
    private static readonly Uri Endpoint = new("https://api.clay.test/v3/mcp");
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    #endregion

    #region Helpers

    private static async Task<(ListToolsResult First, ListToolsResult Second)> ListConcurrentlyAsync(McpClient client)
    {
        var results = await Task.WhenAll(
            client.ListToolsAsync(new ListToolsRequestParams()).AsTask(),
            client.ListToolsAsync(new ListToolsRequestParams()).AsTask());
        return (results[0], results[1]);
    }

    private static async Task ExpireCachedTokenAsync(TestTokenStore store)
    {
        var expired = JsonSerializer.Deserialize<TokenContainer>(
            JsonSerializer.SerializeToUtf8Bytes(await store.GetTokensAsync(default)))!;
        expired.ObtainedAt = DateTimeOffset.UnixEpoch;
        await store.StoreTokensAsync(expired, default);
    }

    private static async Task<RunningBridge> StartAsync(FakeClay upstream, TestTokenStore store)
    {
        var toServer = new Pipe();
        var toClient = new Pipe();
        var clientInput = toServer.Writer.AsStream();
        var serverOutput = toClient.Writer.AsStream();
        var localTransport = new StreamServerTransport(toServer.Reader.AsStream(), serverOutput);
        using var startup = new CancellationTokenSource(Timeout);
        var relay = RunLocalRelayAsync();
        try
        {
            var client = await McpClient.CreateAsync(
                new StreamClientTransport(clientInput, toClient.Reader.AsStream()),
                new() { ProtocolVersion = ProtocolVersion }, cancellationToken: startup.Token);
            return new RunningBridge(client, clientInput, relay);
        }
        catch
        {
            await clientInput.DisposeAsync();
            await relay.WaitAsync(Timeout);
            throw;
        }

        async Task RunLocalRelayAsync()
        {
            await using var output = serverOutput;
            using var sender = new HttpMessageInvoker(upstream, disposeHandler: false);
            await ClayBridge.RunRelayAsync(Endpoint, store, new ForwardingHandler(sender),
                upstream.AuthorizeAsync, new BridgeTimeProvider(), startup.Token, localTransport);
        }
    }

    private sealed class RunningBridge(McpClient client, Stream clientInput, Task relay) : IAsyncDisposable
    {
        public McpClient Client => client;

        public async ValueTask DisposeAsync()
        {
            await clientInput.DisposeAsync();
            await relay.WaitAsync(Timeout);
            await client.DisposeAsync();
        }
    }

    private sealed class ForwardingHandler(HttpMessageInvoker sender) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            sender.SendAsync(request, cancellationToken);
    }

    private sealed class BridgeTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddDays(1);
    }

    private sealed class TestTokenStore : IClayTokenStore
    {
        private TokenContainer? _tokens;

        public Action? BeforeRead { get; set; }

        public ValueTask<IDisposable> AcquireTokenLeaseAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult(Substitute.For<IDisposable>());

        public ValueTask<TokenContainer?> GetTokensAsync(CancellationToken cancellationToken)
        {
            BeforeRead?.Invoke();
            return ValueTask.FromResult(Volatile.Read(ref _tokens));
        }

        public ValueTask StoreTokensAsync(TokenContainer tokens, CancellationToken cancellationToken)
        {
            Volatile.Write(ref _tokens, tokens);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeClay : HttpMessageHandler
    {
        private readonly HashSet<string> _grantedScopes = [];

        public int Registrations { get; private set; }
        public int BrowserSignIns { get; private set; }
        public int Initializations { get; private set; }
        public List<string> Grants { get; } = [];
        public List<string> ToolSessions { get; } = [];
        public List<string?> ToolAuthorizationTokens { get; } = [];
        public List<string> RequestedScopes { get; } = [];
        public string? AcceptedAccessToken { get; set; }
        public string? RequiredToolScope { get; set; }
        public bool ForbidToolCallWithoutChallenge { get; set; }
        public bool FailTokenEndpoint { get; set; }
        public bool RejectRefreshToken { get; set; }
        public Func<AuthorizationCallbackContext, CancellationToken, Task<AuthorizationResult?>>? AuthorizeOverride { get; set; }
        public bool ExpireSession { get; set; }
        public bool DropToolResult { get; set; }

        public Task<AuthorizationResult?> AuthorizeAsync(AuthorizationCallbackContext context, CancellationToken cancellationToken)
        {
            if (AuthorizeOverride is not null)
            {
                return AuthorizeOverride(context, cancellationToken);
            }

            BrowserSignIns++;
            var query = QueryHelpers.ParseQuery(context.AuthorizationUri.Query);
            query["code_challenge_method"].ToString().ShouldBe("S256");
            query["code_challenge"].ToString().ShouldNotBeNullOrEmpty();
            if (query.TryGetValue("scope", out var scopeValues))
            {
                foreach (var scope in scopeValues.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    RequestedScopes.Add(scope);
                    _grantedScopes.Add(scope);
                }
            }

            return Task.FromResult<AuthorizationResult?>(new() { Code = "test-code", State = query["state"].ToString() });
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            return request.RequestUri!.AbsolutePath switch
            {
                "/.well-known/oauth-protected-resource/v3/mcp" => Json(new
                {
                    resource = Endpoint.AbsoluteUri,
                    authorization_servers = new[] { Endpoint.GetLeftPart(UriPartial.Authority) },
                }),
                "/.well-known/oauth-authorization-server" => Json(new
                {
                    issuer = Endpoint.GetLeftPart(UriPartial.Authority),
                    authorization_endpoint = "https://app.clay.test/oauth/authorize",
                    registration_endpoint = new Uri(Endpoint, "/oauth/register"),
                    token_endpoint = new Uri(Endpoint, "/oauth/token"),
                    code_challenge_methods_supported = new[] { "S256" },
                    token_endpoint_auth_methods_supported = new[] { "client_secret_basic" },
                }),
                "/oauth/register" => Register(),
                "/oauth/token" => await IssueTokensAsync(request, token),
                "/v3/mcp" => await HandleMcpAsync(request, token),
                _ => throw new InvalidOperationException($"Unexpected request to {request.RequestUri}"),
            };
        }

        private HttpResponseMessage Register()
        {
            Registrations++;
            return Json(new { client_id = "test-client", client_secret = "test-secret", token_endpoint_auth_method = "client_secret_basic" }, HttpStatusCode.Created);
        }

        private async Task<HttpResponseMessage> IssueTokensAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (FailTokenEndpoint)
            {
                return Json(new { error = "server_error" }, HttpStatusCode.InternalServerError);
            }

            request.Headers.Authorization?.Scheme.ShouldBe("Basic");
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(token));
            var grant = form["grant_type"].ToString();
            if (grant == "refresh_token")
            {
                if (RejectRefreshToken)
                {
                    return Json(new { error = "invalid_grant" }, HttpStatusCode.BadRequest);
                }

                form["refresh_token"].ToString().ShouldBe($"refresh-{Grants.Count}");
            }
            else
            {
                form["code"].ToString().ShouldBe("test-code");
                form["code_verifier"].ToString().ShouldNotBeNullOrEmpty();
            }

            Grants.Add(grant);
            AcceptedAccessToken = $"access-{Grants.Count}";
            return Json(new { access_token = AcceptedAccessToken, refresh_token = $"refresh-{Grants.Count}", token_type = "Bearer", expires_in = 3600 });
        }

        private async Task<HttpResponseMessage> HandleMcpAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Method == HttpMethod.Delete)
            {
                return new(HttpStatusCode.NoContent);
            }

            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            var message = body.RootElement;
            var method = message.GetProperty("method").GetString();
            var session = request.Headers.TryGetValues("Mcp-Session-Id", out var ids) ? ids.Single() : null;
            if (method == RequestMethods.ToolsCall)
            {
                message.GetProperty("params").GetProperty("name").GetString().ShouldBe(CreditSpendingTool);
                ToolSessions.Add(session!);
                ToolAuthorizationTokens.Add(request.Headers.Authorization?.Parameter);
            }

            if (AcceptedAccessToken is null || request.Headers.Authorization?.Parameter != AcceptedAccessToken)
            {
                var response = new HttpResponseMessage(HttpStatusCode.Unauthorized);
                var metadata = new Uri(Endpoint, "/.well-known/oauth-protected-resource/v3/mcp");
                response.Headers.WwwAuthenticate.Add(new AuthenticationHeaderValue("Bearer", $"resource_metadata=\"{metadata}\""));
                return response;
            }

            if (method == RequestMethods.ToolsCall && ForbidToolCallWithoutChallenge)
            {
                return new(HttpStatusCode.Forbidden);
            }

            if (method == RequestMethods.ToolsCall && RequiredToolScope is not null && !_grantedScopes.Contains(RequiredToolScope))
            {
                var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
                var metadata = new Uri(Endpoint, "/.well-known/oauth-protected-resource/v3/mcp");
                response.Headers.WwwAuthenticate.Add(new AuthenticationHeaderValue(
                    "Bearer", $"error=\"insufficient_scope\", scope=\"{RequiredToolScope}\", resource_metadata=\"{metadata}\""));
                return response;
            }

            if (method == RequestMethods.Initialize)
            {
                session.ShouldBeNull();
                Initializations++;
                ExpireSession = false;
                var response = Reply(message, new
                {
                    protocolVersion = ProtocolVersion,
                    serverInfo = new { name = "Fake Clay", version = "1" },
                    capabilities = new { tools = new { } },
                });
                response.Headers.Add("Mcp-Session-Id", $"session-{Initializations}");
                return response;
            }

            session.ShouldBe($"session-{Initializations}");
            if (ExpireSession)
            {
                return new(HttpStatusCode.NotFound);
            }

            return method switch
            {
                NotificationMethods.InitializedNotification => new(HttpStatusCode.Accepted),
                RequestMethods.ToolsList => Reply(message, new { tools = new[] { new { name = CreditSpendingTool, inputSchema = new { type = "object" } } } }),
                RequestMethods.ToolsCall when DropToolResult => new(HttpStatusCode.OK),
                RequestMethods.ToolsCall => Reply(message, new { content = new[] { new { type = "text", text = "enriched" } } }),
                _ => throw new InvalidOperationException($"Unexpected MCP method {method}"),
            };
        }

        private static HttpResponseMessage Reply(JsonElement message, object result) =>
            Json(new { jsonrpc = "2.0", id = message.GetProperty("id"), result });

        private static HttpResponseMessage Json(object body, HttpStatusCode status = HttpStatusCode.OK) =>
            new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
    }

    #endregion
}
