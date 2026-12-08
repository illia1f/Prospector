using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Authentication;
using Prospector.Mcp.Clay;

namespace Prospector.Mcp.Tests.Clay;

public sealed class ClayBrowserCallbackTests
{
    [Theory]
    [InlineData("http://app.clay.com/oauth/authorize?state=expected")]
    [InlineData("https://evil.example/oauth/authorize?state=expected")]
    [InlineData("https://app.clay.com:8443/oauth/authorize?state=expected")]
    [InlineData("https://user:pass@app.clay.com/oauth/authorize?state=expected")]
    [InlineData("https://app.clay.com/oauth/other?state=expected")]
    public async Task Given_UnexpectedAuthorizationEndpoint_When_AuthorizeAsync_Then_ThrowsWithoutOpeningBrowser(string authorizationUrl)
    {
        var opened = false;
        var context = new AuthorizationCallbackContext
        {
            AuthorizationUri = new Uri(authorizationUrl),
            RedirectUri = ClayBrowserCallback.RedirectUri,
        };

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => ClayBrowserCallback.AuthorizeAsync(context, _ => opened = true, CancellationToken.None));

        exception.Message.ShouldContain("unexpected browser sign-in endpoint", Case.Sensitive);
        opened.ShouldBeFalse();
    }

    [Fact]
    public async Task Given_UnexpectedRedirectUri_When_AuthorizeAsync_Then_ThrowsWithoutOpeningBrowser()
    {
        var opened = false;
        var context = new AuthorizationCallbackContext
        {
            AuthorizationUri = new Uri("https://app.clay.com/oauth/authorize?state=expected"),
            RedirectUri = new Uri("http://127.0.0.1:9999/oauth/callback/"),
        };

        await Should.ThrowAsync<InvalidOperationException>(
            () => ClayBrowserCallback.AuthorizeAsync(context, _ => opened = true, CancellationToken.None));

        opened.ShouldBeFalse();
    }

    [Theory]
    [InlineData("evil.example:47173", "?code=abc&state=expected")]
    [InlineData("127.0.0.1:47173", "?code=abc")]
    [InlineData("127.0.0.1:47173", "?code=abc&state=wrong")]
    [InlineData("127.0.0.1:47173", "?code=abc&state=expected&state=expected")]
    [InlineData("127.0.0.1:47173", "?code=abc&state=expected&iss=one&iss=two")]
    public async Task Given_InvalidCallbackRequest_When_HandleCallbackAsync_Then_ReturnsBadRequestWithoutCompletingResult(
        string host, string queryString)
    {
        var http = CreateHttpContext(host, queryString);
        var result = new TaskCompletionSource<AuthorizationResult?>(TaskCreationOptions.RunContinuationsAsynchronously);

        await ClayBrowserCallback.HandleCallbackAsync(http, "expected", result, CancellationToken.None);

        http.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        result.Task.IsCompleted.ShouldBeFalse();
    }

    [Theory]
    [InlineData("?error=access_denied&state=expected")]
    [InlineData("?code=abc&error=access_denied&state=expected")]
    [InlineData("?state=expected")]
    public async Task Given_DeclinedOrCodeMissingCallback_When_HandleCallbackAsync_Then_ReturnsBadRequestAndCompletesWithoutCode(
        string queryString)
    {
        var http = CreateHttpContext(ClayBrowserCallback.RedirectUri.Authority, queryString);
        var result = new TaskCompletionSource<AuthorizationResult?>(TaskCreationOptions.RunContinuationsAsynchronously);

        await ClayBrowserCallback.HandleCallbackAsync(http, "expected", result, CancellationToken.None);

        http.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        http.Response.Headers["Referrer-Policy"].ToString().ShouldBe("no-referrer");
        var authorization = await result.Task;
        authorization.ShouldNotBeNull();
        authorization.Code.ShouldBeNull();
        authorization.State.ShouldBe("expected");
    }

    [Fact]
    public async Task Given_AcceptedCallback_When_HandleCallbackAsync_Then_ReturnsOkAndCompletesWithCode()
    {
        var http = CreateHttpContext(
            ClayBrowserCallback.RedirectUri.Authority,
            "?code=auth-code&state=expected&iss=https://api.clay.com");
        var result = new TaskCompletionSource<AuthorizationResult?>(TaskCreationOptions.RunContinuationsAsynchronously);

        await ClayBrowserCallback.HandleCallbackAsync(http, "expected", result, CancellationToken.None);

        http.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        http.Response.Headers["Referrer-Policy"].ToString().ShouldBe("no-referrer");
        var authorization = await result.Task;
        authorization.ShouldNotBeNull();
        authorization.Code.ShouldBe("auth-code");
        authorization.State.ShouldBe("expected");
        authorization.Iss.ShouldBe("https://api.clay.com");
    }

    #region Helpers

    private static DefaultHttpContext CreateHttpContext(string host, string queryString)
    {
        var http = new DefaultHttpContext();
        http.Request.Host = new HostString(host);
        http.Request.QueryString = new QueryString(queryString);
        http.Response.Body = new MemoryStream();
        return http;
    }

    #endregion
}
