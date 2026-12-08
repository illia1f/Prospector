using System.Net;
using System.Net.Http.Headers;
using ModelContextProtocol.Authentication;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Prospector.Mcp.Clay;

internal sealed class ClayAccessTokenProvider : IAsyncDisposable
{
    private readonly IClayTokenStore _cache;
    private readonly TimeProvider _timeProvider;
    private readonly OAuthProbe _probe;
    private readonly HttpClientTransport _transport;
    private readonly Dictionary<string, string> _probeHeaders = [];

    public ClayAccessTokenProvider(
        Uri endpoint, IClayTokenStore cache,
        Func<AuthorizationCallbackContext, CancellationToken, Task<AuthorizationResult?>> authorize,
        HttpMessageInvoker api, TimeProvider timeProvider)
    {
        _cache = cache;
        _timeProvider = timeProvider;
        _probe = new OAuthProbe(endpoint, api);
        var issuer = new Uri(endpoint.GetLeftPart(UriPartial.Authority));
        var probeHttp = new HttpClient(_probe) { Timeout = Timeout.InfiniteTimeSpan };
        // Keep the SDK provider's scope and step-up history across credential exchanges.
        _transport = new HttpClientTransport(new()
        {
            Endpoint = endpoint,
            TransportMode = HttpTransportMode.StreamableHttp,
            EnableStandaloneGetStream = false,
            AdditionalHeaders = _probeHeaders,
            OAuth = new ClientOAuthOptions
            {
                RedirectUri = ClayBrowserCallback.RedirectUri,
                AuthorizationCallbackHandler = authorize,
                AuthServerSelector = servers => servers.FirstOrDefault(server => server == issuer),
                DynamicClientRegistration = new() { ClientName = ClayBridge.Name },
                TokenCache = cache,
            },
        }, probeHttp, ownsHttpClient: true);
    }

    public async ValueTask<string?> GetCachedAccessTokenAsync(CancellationToken cancellationToken)
    {
        TokenContainer? tokens = await _cache.GetTokensAsync(cancellationToken);
        return IsUsable(tokens) ? tokens!.AccessToken : null;
    }

    public Task<string> AcquireAccessTokenAsync(
        Func<HttpRequestMessage> createInitializeRequest, CancellationToken cancellationToken) =>
        AcquireAccessTokenAsync(null, null, createInitializeRequest, cancellationToken);

    public Task<string> AcquireAccessTokenAsync(
        HttpResponseMessage challenge, AuthenticationHeaderValue? rejectedAuthorization, CancellationToken cancellationToken) =>
        AcquireAccessTokenAsync(challenge, rejectedAuthorization, null, cancellationToken);

    private async Task<string> AcquireAccessTokenAsync(
        HttpResponseMessage? challenge, AuthenticationHeaderValue? rejectedAuthorization,
        Func<HttpRequestMessage>? createInitializeRequest, CancellationToken cancellationToken)
    {
        using var lease = await _cache.AcquireTokenLeaseAsync(cancellationToken);
        var accessToken = await GetCachedAccessTokenAsync(cancellationToken);
        if (challenge?.StatusCode != HttpStatusCode.Forbidden &&
            accessToken is not null && accessToken != rejectedAuthorization?.Parameter)
        {
            return accessToken;
        }

        try
        {
            _probe.Challenge = challenge;
            _probe.CreateInitializeRequest = createInitializeRequest;
            if (rejectedAuthorization is not null)
            {
                // Give the SDK the token that actually received the challenge, even if the cache has changed.
                _probeHeaders.Add("Authorization", rejectedAuthorization.ToString());
            }

            await using var probe = await _transport.ConnectAsync(cancellationToken);
            // The probe handles the SDK's initial and retried notifications locally.
            await probe.SendMessageAsync(
                new JsonRpcNotification { Method = NotificationMethods.InitializedNotification }, cancellationToken);
        }
        finally
        {
            _probe.Challenge = null;
            _probe.CreateInitializeRequest = null;
            _probeHeaders.Clear();
        }

        return await GetCachedAccessTokenAsync(cancellationToken)
            ?? throw new InvalidOperationException("Clay returned no usable access token.");
    }

    public ValueTask DisposeAsync() => _transport.DisposeAsync();

    private bool IsUsable(TokenContainer? tokens) =>
        tokens is { AccessToken.Length: > 0 } &&
        (tokens.ExpiresIn is null || _timeProvider.GetUtcNow() < tokens.ObtainedAt.AddSeconds(tokens.ExpiresIn.Value));

    private sealed class OAuthProbe(Uri endpoint, HttpMessageInvoker api) : HttpMessageHandler
    {
        public HttpResponseMessage? Challenge { private get; set; }
        public Func<HttpRequestMessage>? CreateInitializeRequest { private get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method != HttpMethod.Post || request.RequestUri != endpoint)
            {
                return await api.SendAsync(request, cancellationToken);
            }

            if (Challenge is { } original)
            {
                Challenge = null;
                var response = new HttpResponseMessage(original.StatusCode);
                foreach (var header in original.Headers.WwwAuthenticate)
                {
                    response.Headers.WwwAuthenticate.Add(header);
                }

                return response;
            }

            if (request.Headers.Authorization?.Parameter is { Length: > 0 })
            {
                return new HttpResponseMessage(HttpStatusCode.Accepted);
            }

            // A running session may need new credentials before sending its next tool call.
            using var discovery = CreateInitializeRequest?.Invoke()
                ?? throw new InvalidOperationException("Clay OAuth needs an initialize request or an upstream challenge.");
            return await api.SendAsync(discovery, cancellationToken);
        }
    }
}
