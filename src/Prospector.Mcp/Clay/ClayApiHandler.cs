namespace Prospector.Mcp.Clay;

internal sealed class ClayApiHandler(Uri issuer, HttpMessageHandler innerHandler)
    : DelegatingHandler(innerHandler)
{
    public ClayApiHandler(Uri issuer)
        : this(issuer, new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    { }
    
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Clay publishes its sign-in endpoint separately. All SDK HTTP traffic stays on its API origin.
        if (request.RequestUri is not { Scheme: "https", UserInfo.Length: 0 } uri ||
            new Uri(uri.GetLeftPart(UriPartial.Authority)) != issuer)
        {
            throw new HttpRequestException("Clay returned an unexpected API or OAuth endpoint.");
        }

        return base.SendAsync(request, cancellationToken);
    }
}
