using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ModelContextProtocol.Authentication;

namespace Prospector.Mcp.Clay;

internal static class ClayBrowserCallback
{
    public static Uri RedirectUri { get; } = new("http://127.0.0.1:47173/oauth/callback/");

    public static Task<AuthorizationResult?> AuthorizeAsync(
        AuthorizationCallbackContext context, CancellationToken cancellationToken) =>
        AuthorizeAsync(context, OpenBrowser, cancellationToken);

    public static async Task<AuthorizationResult?> AuthorizeAsync(
        AuthorizationCallbackContext context, Action<Uri> openBrowser, CancellationToken cancellationToken)
    {
        var authorizationUri = context.AuthorizationUri;
        if (authorizationUri is not { Scheme: "https", Host: "app.clay.com", IsDefaultPort: true, UserInfo.Length: 0, AbsolutePath: "/oauth/authorize" }
            || context.RedirectUri != RedirectUri)
        {
            throw new InvalidOperationException("Clay returned an unexpected browser sign-in endpoint.");
        }

        var expectedState = HttpUtility.ParseQueryString(authorizationUri.Query)["state"];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        var result = new TaskCompletionSource<AuthorizationResult?>(TaskCreationOptions.RunContinuationsAsynchronously);

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false);
            options.Listen(IPAddress.Loopback, RedirectUri.Port);
        });
        await using var callback = builder.Build();
        callback.MapGet(RedirectUri.AbsolutePath,
            http => HandleCallbackAsync(http, expectedState, result, timeout.Token));

        await callback.StartAsync(timeout.Token);
        // A desktop launcher can return successfully even if the browser never opens.
        var instructions = $"If the browser does not open, use this Clay sign-in URL on this machine.\n{authorizationUri.AbsoluteUri}";
        await Console.Error.WriteLineAsync(instructions.AsMemory(), timeout.Token);
        try
        {
            openBrowser(authorizationUri);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            await Console.Error.WriteLineAsync("Clay is waiting for the manual sign-in callback.".AsMemory(), timeout.Token);
        }

        return await result.Task.WaitAsync(timeout.Token);
    }

    internal static async Task HandleCallbackAsync(
        HttpContext http, string? expectedState, TaskCompletionSource<AuthorizationResult?> result,
        CancellationToken cancellationToken)
    {
        var query = http.Request.Query;
        if (http.Request.Host.Value != RedirectUri.Authority ||
            query["state"].Count != 1 || string.IsNullOrEmpty(expectedState) || query["state"][0] != expectedState ||
            query["iss"].Count > 1)
        {
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        StringValues code = query["code"];
        var accepted = code.Count == 1 && !StringValues.IsNullOrEmpty(code) && !query.ContainsKey("error");
        http.Response.StatusCode = accepted ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest;
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers["Referrer-Policy"] = "no-referrer";
        http.Response.ContentType = "text/plain; charset=utf-8";
        await http.Response.WriteAsync(accepted
            ? "Clay sign-in response received. Return to Codex."
            : "Clay sign-in was declined or failed. Return to Codex.", cancellationToken);
        await http.Response.CompleteAsync();
        result.TrySetResult(new AuthorizationResult
        {
            Code = accepted ? code[0] : null,
            State = expectedState,
            Iss = query["iss"].FirstOrDefault(),
        });
    }

    private static void OpenBrowser(Uri authorizationUri)
    {
        if (OperatingSystem.IsWindows())
        {
            using var windowsBrowser = Process.Start(new ProcessStartInfo(authorizationUri.AbsoluteUri) { UseShellExecute = true });
            return;
        }

        // Redirect at the OS level so the browser and its descendants cannot consume or corrupt MCP stdio.
        var command = OperatingSystem.IsMacOS()
            ? """exec /usr/bin/open "$1" </dev/null >/dev/null"""
            : """
              exec </dev/null >/dev/null
              if command -v xdg-open >/dev/null; then exec xdg-open "$1"; fi
              if command -v gnome-open >/dev/null; then exec gnome-open "$1"; fi
              exec kfmclient openURL "$1"
              """;
        using var browser = Process.Start(new ProcessStartInfo("/bin/sh")
        {
            ArgumentList = { "-c", command, "clay-browser", authorizationUri.AbsoluteUri },
        });
    }
}
