using System.Net;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Prospector.Mcp.Clay;

internal sealed class ClayUpstreamSession(Uri endpoint, HttpClient http, TimeSpan initializationTimeout) : IAsyncDisposable
{
    private readonly SemaphoreSlim _connectionLock = new(1);
    private McpClient? _client;

    public async Task ConnectAsync(CancellationToken cancellationToken) => await GetClientAsync(cancellationToken);

    public async Task<ListToolsResult> ListToolsAsync(ListToolsRequestParams request, CancellationToken cancellationToken)
    {
        var client = await GetClientAsync(cancellationToken);
        try
        {
            return await client.ListToolsAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception) when (IsSessionExpired(client, exception))
        {
            await WaitForCompletionAsync(client, cancellationToken);
            throw new McpException("The Clay session expired. Request the tool list again to connect to a new session.", exception);
        }
    }

    public async Task<CallToolResult> CallToolAsync(CallToolRequestParams request, CancellationToken cancellationToken)
    {
        McpClient client;
        try
        {
            client = await GetClientAsync(cancellationToken);
        }
        catch (ClayAuthorizationException)
        {
            return InterruptedToolCall("Clay authorization or sign-in failed. The tool call did not run.");
        }
        catch (Exception exception) when (
            exception is HttpRequestException or McpException and not ClayCredentialStoreAccessException or TimeoutException)
        {
            return InterruptedToolCall("Clay could not open a session. The tool call did not reach Clay.");
        }

        try
        {
            return await client.CallToolAsync(request, cancellationToken);
        }
        catch (ClayAuthorizationException)
        {
            return InterruptedToolCall("Clay authorization or sign-in failed. The tool call did not run.");
        }
        catch (HttpRequestException exception) when (IsSessionExpired(client, exception))
        {
            await WaitForCompletionAsync(client, cancellationToken);
            return InterruptedToolCall("The Clay session expired.");
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return InterruptedToolCall("Clay rejected the tool call's authorization.");
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
            (exception is HttpRequestException or OperationCanceledException or McpException and not McpProtocolException ||
                client.Completion.IsCompleted && exception is ObjectDisposedException))
        {
            return InterruptedToolCall("Clay did not return a tool result. The call may have spent credits. Check its outcome first.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        using var connectionLock = _connectionLock;
        if (_client is not null)
        {
            await _client.DisposeAsync();
        }
    }

    private async Task<McpClient> GetClientAsync(CancellationToken cancellationToken)
    {
        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_client is { } client)
            {
                if (!client.Completion.IsCompleted)
                {
                    return client;
                }

                _client = null;
                await client.DisposeAsync();
            }

            // A new transport starts with initialize and no upstream session ID.
            var transport = new HttpClientTransport(new()
            {
                Endpoint = endpoint,
                TransportMode = HttpTransportMode.StreamableHttp,
                EnableStandaloneGetStream = false,
            }, http);
            _client = await McpClient.CreateAsync(transport, new McpClientOptions
            {
                // Clay's initialize response uses this revision, which the SDK requires when pinned.
                ProtocolVersion = "2025-06-18",
                InitializationTimeout = initializationTimeout,
            }, cancellationToken: cancellationToken);
            return _client;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private static bool IsSessionExpired(McpClient client, HttpRequestException exception) =>
        exception.StatusCode == HttpStatusCode.NotFound && client.SessionId is not null;

    private static async Task WaitForCompletionAsync(McpClient client, CancellationToken cancellationToken)
    {
        try
        {
            await client.Completion.WaitAsync(cancellationToken);
        }
        catch when (!cancellationToken.IsCancellationRequested)
        {
            // Transport teardown may fault or cancel client.Completion; GetClientAsync only needs it completed.
        }
    }

    private static CallToolResult InterruptedToolCall(string reason) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = $"{reason} To run the tool again, retry explicitly." }],
    };
}
