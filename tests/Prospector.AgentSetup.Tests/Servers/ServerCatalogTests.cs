using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Tests.Servers;

public sealed class ServerCatalogTests
{
    [Fact]
    public void Given_LocalMode_When_GetServers_Then_StartsThePublishedServerWithDotnet()
    {
        var prospector = ServerCatalog.GetServers(RunMode.Local, Root)[0].ShouldBeOfType<StdioServer>();

        prospector.Name.ShouldBe("prospector");
        prospector.Command.ShouldBe("dotnet");
        prospector.Args.ShouldBe(["/repo/publish/mcp/Prospector.Mcp.dll"]);
    }

    [Fact]
    public void Given_DockerMode_When_GetServers_Then_RunsTheComposeMcpServiceWithoutATty()
    {
        var prospector = ServerCatalog.GetServers(RunMode.Docker, Root)[0].ShouldBeOfType<StdioServer>();

        prospector.Command.ShouldBe("docker");
        prospector.Args.ShouldBe(["compose", "-f", "/repo/compose.yaml", "run", "--rm", "-T", "mcp"]);
    }

    [Fact]
    public void Given_EveryMode_When_GetServers_Then_ConnectsToHostedClayOverHttp()
    {
        var modes = Enum.GetValues<RunMode>();

        var clayServers = modes.Select(mode => ServerCatalog.GetServers(mode, Root)[1]).OfType<HttpServer>().ToList();

        clayServers.Count.ShouldBe(modes.Length);
        clayServers.ShouldAllBe(clay => clay.Name == "clay" && clay.Url.AbsoluteUri == "https://api.clay.com/v3/mcp");
    }

    #region Initialization

    private static readonly RepoRoot Root = RepoRoot.TryParse("/repo")!;

    #endregion
}
