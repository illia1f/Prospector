using System.Net;
using Prospector.Mcp.Clay;

namespace Prospector.Mcp.Tests.Clay;

public sealed class ClayApiHandlerTests
{
    [Fact]
    public async Task Given_HttpsRequestOnExpectedIssuer_When_SendAsync_Then_ForwardsRequest()
    {
        using var inner = new RecordingHandler();
        using var client = new HttpClient(new ClayApiHandler(Issuer, inner));

        using var response = await client.GetAsync(new Uri("https://api.clay.com/v3/mcp"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.SentUris.ShouldBe([new Uri("https://api.clay.com/v3/mcp")]);
    }

    [Theory]
    [InlineData("http://api.clay.com/v3/mcp")]
    [InlineData("https://evil.example/v3/mcp")]
    [InlineData("https://api.clay.com:8443/v3/mcp")]
    [InlineData("https://user:pass@api.clay.com/v3/mcp")]
    public async Task Given_DisallowedRequestUri_When_SendAsync_Then_ThrowsHttpRequestException(string url)
    {
        using var inner = new RecordingHandler();
        using var client = new HttpClient(new ClayApiHandler(Issuer, inner));

        var exception = await Should.ThrowAsync<HttpRequestException>(() => client.GetAsync(new Uri(url)));

        exception.Message.ShouldContain("unexpected API or OAuth endpoint", Case.Sensitive);
        inner.SentUris.ShouldBeEmpty();
    }

    #region Initialization

    private static readonly Uri Issuer = new("https://api.clay.com");

    #endregion

    #region Helpers

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<Uri?> SentUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            SentUris.Add(request.RequestUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    #endregion
}
