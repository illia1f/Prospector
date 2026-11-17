using Prospector.Application.Platforms.LinkedIn;

namespace Prospector.Application.Tests.Platforms;

public sealed class LinkedInProfileIdentifierTests
{
    [Theory]
    [InlineData("https://www.linkedin.com/in/John-Doe-123/?trk=x")]
    [InlineData("http://linkedin.com/in/john-doe-123")]
    [InlineData("https://uk.linkedin.com/in/JOHN-DOE-123/details/experience/")]
    public void Given_AnySpellingOfTheSameProfile_When_TryIdentify_Then_GivesTheSameKey(string url) =>
        (_identifier.TryIdentify(new Uri(url))?.Value).ShouldBe("linkedin:john-doe-123");

    [Theory]
    [InlineData("https://www.linkedin.com/company/monzo")]
    [InlineData("https://www.linkedin.com/in/")]
    [InlineData("https://example.com/in/john-doe")]
    [InlineData("https://notlinkedin.com/in/john-doe")]
    public void Given_NotALinkedInProfile_When_TryIdentify_Then_ReturnsNull(string url) =>
        _identifier.TryIdentify(new Uri(url)).ShouldBeNull();

    #region Initialization

    private readonly LinkedInProfileIdentifier _identifier = new();

    #endregion
}
