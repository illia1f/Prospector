using Prospector.Application.Platforms;
using Prospector.Application.Platforms.LinkedIn;
using Prospector.Domain;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Tests.Platforms;

public sealed class ProfileKeyResolverTests
{
    [Fact]
    public void Given_RecognisedUrlAndExternalId_When_Resolve_Then_PrefersTheUrl() =>
        _resolver.Resolve(Clay, "https://www.linkedin.com/in/Jane/", "c-1").Value.ShouldBe("linkedin:jane");

    [Theory]
    [InlineData("linkedin.com/in/jane")]
    [InlineData("  www.linkedin.com/in/jane  ")]
    public void Given_UrlWithoutScheme_When_Resolve_Then_StillRecognisesIt(string url) =>
        _resolver.Resolve(Clay, url, null).Value.ShouldBe("linkedin:jane");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://github.com/jane")]
    [InlineData("not a url at all")]
    public void Given_NoRecognisedUrl_When_Resolve_Then_FallsBackToTheSourceId(string? url) =>
        _resolver.Resolve(Clay, url, " c-1 ").Value.ShouldBe("clay:c-1");

    [Fact]
    public void Given_SamePersonFromTwoSources_When_Resolve_Then_GivesOneKey() =>
        _resolver.Resolve(PlatformId.From("apollo"), "https://linkedin.com/in/JANE", "a-9")
            .ShouldBe(_resolver.Resolve(Clay, "linkedin.com/in/jane", "c-1"));

    [Theory]
    [InlineData("https://github.com/jane", null)]
    [InlineData(null, "  ")]
    public void Given_NeitherRecognisedUrlNorExternalId_When_Resolve_Then_ThrowsNamingWhatIsMissing(string? url, string? externalId)
    {
        var error = Should.Throw<DomainException>(() => _resolver.Resolve(Clay, url, externalId));

        error.Message.ShouldContain("profile URL", Case.Sensitive);
        error.Message.ShouldContain("external id", Case.Sensitive);
    }

    [Theory]
    [InlineData("https://www.linkedin.com/in/Jane/")]
    [InlineData("linkedin.com/in/jane")]
    public void Given_RecognisedUrl_When_TryIdentify_Then_GivesItsKey(string url) =>
        (_resolver.TryIdentify(url)?.Value).ShouldBe("linkedin:jane");

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("https://github.com/jane")]
    public void Given_NoRecognisedUrl_When_TryIdentify_Then_ReturnsNull(string? url) =>
        _resolver.TryIdentify(url).ShouldBeNull();

    [Theory]
    [InlineData("javascript://linkedin.com/in/jane")]
    [InlineData("ftp://www.linkedin.com/in/jane")]
    public void Given_ProfileUrlThatIsNotAWebLink_When_TryIdentify_Then_ReturnsNull(string url) =>
        _resolver.TryIdentify(url).ShouldBeNull();

    #region Initialization

    private static readonly PlatformId Clay = PlatformId.From("clay");

    private readonly ProfileKeyResolver _resolver = new([new LinkedInProfileIdentifier()]);

    #endregion
}
