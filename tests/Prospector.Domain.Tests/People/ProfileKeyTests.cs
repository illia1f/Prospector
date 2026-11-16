using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Domain.Tests.People;

public sealed class ProfileKeyTests
{
    [Fact]
    public void Given_PaddedId_When_Create_Then_JoinsPlatformAndTrimmedId()
    {
        var key = ProfileKey.Create(Clay, " abc-1 ");

        key.Value.ShouldBe("clay:abc-1");
        key.Platform.ShouldBe(Clay);
        key.Id.ShouldBe("abc-1");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_NoId_When_Create_Then_Throws(string? id) =>
        Should.Throw<DomainException>(() => ProfileKey.Create(Clay, id));

    [Fact]
    public void Given_SamePlatformAndId_When_Create_Then_KeysAreEqual() =>
        ProfileKey.Create(PlatformId.From("CLAY"), "abc").ShouldBe(ProfileKey.Create(Clay, "abc"));

    [Theory]
    [InlineData("linkedin:john-doe-123")]
    [InlineData("clay:abc")]
    [InlineData("github:jane")]
    public void Given_AnyPlatform_When_Parse_Then_RoundTrips(string stored) =>
        ProfileKey.Parse(stored).Value.ShouldBe(stored);

    [Fact]
    public void Given_IdContainingAColon_When_Parse_Then_KeepsTheWholeId()
    {
        var key = ProfileKey.Parse("clay:abc:def");

        key.Platform.Value.ShouldBe("clay");
        key.Id.ShouldBe("abc:def");
    }

    [Theory]
    [InlineData("jane")]
    [InlineData("linkedin:")]
    [InlineData(":jane")]
    [InlineData("not a slug:jane")]
    public void Given_NotAKey_When_Parse_Then_Throws(string value) =>
        Should.Throw<DomainException>(() => ProfileKey.Parse(value));

    #region Initialization

    private static readonly PlatformId Clay = PlatformId.From("clay");

    #endregion
}
