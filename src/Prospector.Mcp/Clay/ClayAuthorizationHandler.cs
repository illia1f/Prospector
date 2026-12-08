using System.Net;
using System.Net.Http.Headers;
using Microsoft.Net.Http.Headers;
using ModelContextProtocol.Protocol;
using NameValueHeaderValue = Microsoft.Net.Http.Headers.NameValueHeaderValue;

namespace Prospector.Mcp.Clay;

internal sealed class ClayAuthorizationHandler(ClayAccessTokenProvider tokens, HttpMessageHandler apiHandler)
    : DelegatingHandler(apiHandler)
{
    private const string BearerScheme = "Bearer";
    private const string McpMethodHeader = "Mcp-Method";
    private static readonly TimeSpan SessionCleanupTimeout = TimeSpan.FromSeconds(5);
    private volatile Func<HttpRequestMessage>? _createInitializeRequest;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var isSessionCleanup = request.Method == HttpMethod.Delete;
        using var cleanup = isSessionCleanup ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken) : null;
        if (cleanup is not null)
        {
            // The MCP transport sends its best-effort DELETE without a caller deadline.
            cleanup.CancelAfter(SessionCleanupTimeout);
            cancellationToken = cleanup.Token;
        }

        var isInitialize = request.Method == HttpMethod.Post &&
            request.Headers.TryGetValues(McpMethodHeader, out var methods) &&
            methods.Contains(RequestMethods.Initialize, StringComparer.Ordinal);
        var createInitializeRequest = isInitialize ? await CaptureInitializeRequestAsync(request, cancellationToken) : null;
        if (createInitializeRequest is not null)
        {
            _createInitializeRequest = createInitializeRequest;
        }

        var accessToken = await tokens.GetCachedAccessTokenAsync(cancellationToken);
        if (accessToken is null && !isInitialize)
        {
            if (isSessionCleanup)
            {
                // Session cleanup is best effort. It must not start a sign-in or a refresh.
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            var initialize = _createInitializeRequest ?? throw new InvalidOperationException("The Clay session has not initialized.");
            accessToken = await AcquireCredentialsAsync(
                token => tokens.AcquireAccessTokenAsync(initialize, token),
                cancellationToken);
        }

        var authorization = accessToken is null ? null : new AuthenticationHeaderValue(BearerScheme, accessToken);
        request.Headers.Authorization = authorization;
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
        if (isSessionCleanup || !RequiresCredentials(response))
        {
            return response;
        }

        try
        {
            accessToken = await AcquireCredentialsAsync(
                token => tokens.AcquireAccessTokenAsync(response, authorization, token),
                cancellationToken);
        }
        catch
        {
            response.Dispose();
            throw;
        }

        if (createInitializeRequest is null)
        {
            // Surface tool failures after renewing credentials for the next request.
            return response;
        }

        response.Dispose();
        using var retry = createInitializeRequest();
        retry.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, accessToken);
        return await base.SendAsync(retry, cancellationToken);
    }

    private static async Task<Func<HttpRequestMessage>> CaptureInitializeRequestAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var endpoint = request.RequestUri;
        var headers = request.Headers.NonValidated.ToArray();
        var content = request.Content!;
        var body = await content.ReadAsByteArrayAsync(cancellationToken);
        var contentHeaders = content.Headers.NonValidated.ToArray();

        return () =>
        {
            var initialize = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new ByteArrayContent(body) };
            foreach (var header in headers)
            {
                initialize.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            foreach (var header in contentHeaders)
            {
                initialize.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            return initialize;
        };
    }

    private static async Task<string> AcquireCredentialsAsync(
        Func<CancellationToken, Task<string>> acquire, CancellationToken cancellationToken)
    {
        try
        {
            return await acquire(cancellationToken);
        }
        catch (ClayCredentialStoreAccessException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ClayAuthorizationException(
                "Clay authorization or sign-in failed. Sign in to Clay and retry.", exception);
        }
    }

    private static bool RequiresCredentials(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.Unauthorized ||
        response.StatusCode == HttpStatusCode.Forbidden && response.Headers.WwwAuthenticate.Any(static header =>
            header.Scheme.Equals(BearerScheme, StringComparison.OrdinalIgnoreCase) &&
            header.Parameter is { } parameters &&
            NameValueHeaderValue.TryParseList([parameters], out var values) &&
            NameValueHeaderValue.Find(values, "error") is { } error &&
            HeaderUtilities.RemoveQuotes(error.Value).Equals("insufficient_scope", StringComparison.OrdinalIgnoreCase));
}
