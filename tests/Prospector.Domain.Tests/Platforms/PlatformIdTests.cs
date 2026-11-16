using Prospector.Domain.Platforms;

namespace Prospector.Domain.Tests.Platforms;

public sealed class PlatformIdTests
{
    [Theory]
    [InlineData("clay")]
    [InlineData("Clay")]
    [InlineData("  CLAY  ")]
    public void Given_AnySpellingOfTheSameName_When_From_Then_GivesTheSameId(string value) =>
        PlatformId.From(value).ShouldBe(PlatformId.From("clay"));

    [Theory]
    [InlineData("hacker-news")]
    [InlineData("y2k")]
    public void Given_LettersDigitsAndHyphens_When_From_Then_AcceptsThem(string value) =>
        PlatformId.From(value).Value.ShouldBe(value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("clay:1")]
    [InlineData("job board")]
    [InlineData("linkedin.com")]
    public void Given_NotASlug_When_From_Then_Throws(string? value) =>
        Should.Throw<DomainException>(() => PlatformId.From(value));
}
