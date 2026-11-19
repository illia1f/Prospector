using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Tests.Servers;

public sealed class RepoRootTests
{
    [Theory]
    [InlineData(@"C:\Users\me\Prospector", "C:/Users/me/Prospector")]
    [InlineData(@"C:\Users\me\Prospector\", "C:/Users/me/Prospector")]
    [InlineData("d:/work/Prospector", "d:/work/Prospector")]
    [InlineData("/home/me/Prospector/", "/home/me/Prospector")]
    [InlineData(@"/home/me/odd\name", @"/home/me/odd\name")]
    public void Given_AbsolutePath_When_TryParse_Then_NormalizesIt(string path, string expected)
    {
        (RepoRoot.TryParse(path)?.Value).ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Prospector")]
    [InlineData("./Prospector")]
    [InlineData("C:Prospector")]
    [InlineData(@"\\server\share\Prospector")]
    public void Given_RelativeOrUnsupportedPath_When_TryParse_Then_ReturnsNull(string path)
    {
        RepoRoot.TryParse(path).ShouldBeNull();
    }

    [Fact]
    public void Given_RelativeFile_When_Combine_Then_JoinsWithForwardSlash()
    {
        RepoRoot.TryParse(@"C:\repo")!.Combine("compose.yaml").ShouldBe("C:/repo/compose.yaml");
    }
}
