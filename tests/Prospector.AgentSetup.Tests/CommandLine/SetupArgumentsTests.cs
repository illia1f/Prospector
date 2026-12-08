using Prospector.AgentSetup.CommandLine;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Tests.CommandLine;

public sealed class SetupArgumentsTests
{
    [Fact]
    public void Given_ValidArgumentsInAnyOptionOrder_When_TryParse_Then_ReadsTargetModeAndRepo()
    {
        SetupArguments.TryParse(["codex", "--repo", "/repo", "--mode", "docker"], out var arguments, out _).ShouldBeTrue();

        arguments.Target.ShouldBe(ConfigTarget.Codex);
        arguments.Mode.ShouldBe(RunMode.Docker);
        arguments.Repo.Value.ShouldBe("/repo");
    }

    [Fact]
    public void Given_AgentsTarget_When_TryParse_Then_TakesTheSameOptionsAsTheAgents()
    {
        SetupArguments.TryParse(["agents", "--mode", "local", "--repo", "/repo"], out var arguments, out _).ShouldBeTrue();

        arguments.Target.ShouldBe(ConfigTarget.Agents);
        arguments.Mode.ShouldBe(RunMode.Local);
    }

    [Fact]
    public void Given_ClaudeSettingsTarget_When_TryParse_Then_KeepsItSeparateFromTheClaudeMcpConfig()
    {
        SetupArguments.TryParse(["claude-settings", "--mode", "local", "--repo", "/repo"], out var arguments, out _).ShouldBeTrue();

        arguments.Target.ShouldBe(ConfigTarget.ClaudeSettings);
    }

    [Fact]
    public void Given_CodexTargetWithHostedClayAndMcpDir_When_TryParse_Then_ParsesOptionalFlags()
    {
        SetupArguments.TryParse(
            ["codex", "--mode", "docker", "--repo", "/repo", "--mcp-dir", "publish/mcp/abc123", "--hosted-clay"],
            out var arguments, out _).ShouldBeTrue();

        arguments.Target.ShouldBe(ConfigTarget.Codex);
        arguments.Mode.ShouldBe(RunMode.Docker);
        arguments.UseHostedClay.ShouldBeTrue();
        arguments.McpDirectory.ShouldBe("publish/mcp/abc123");
    }

    [Theory]
    [InlineData("agents")]
    [InlineData("claude")]
    [InlineData("claude-settings")]
    public void Given_HostedClayOnNonCodexTarget_When_TryParse_Then_RejectsOption(string target)
    {
        SetupArguments.TryParse([target, "--mode", "local", "--repo", "/repo", "--hosted-clay"], out _, out var error)
            .ShouldBeFalse();

        error.ShouldBe("--hosted-clay requires the Codex target.");
    }

    [Theory]
    [InlineData(new[] { "codex", "--mode", "local", "--repo", "/repo", "--hosted-clay", "--hosted-clay" }, "Invalid or repeated option '--hosted-clay'.")]
    [InlineData(new[] { "codex", "--mode", "local", "--repo", "/repo", "--mcp-dir", "publish/mcp/a", "--mcp-dir", "publish/mcp/b" }, "Invalid or repeated option '--mcp-dir'.")]
    [InlineData(new[] { "codex", "--mode", "local", "--repo", "/repo", "--unknown" }, "Invalid or repeated option '--unknown'.")]
    [InlineData(new[] { "codex", "--mode", "local", "--repo", "/repo", "--mcp-dir" }, "--mcp-dir requires a relative path.")]
    [InlineData(new[] { "codex", "--mode", "local", "--repo", "/repo", "--mcp-dir", "--hosted-clay" }, "--mcp-dir requires a relative path.")]
    public void Given_RepeatedOrMissingOptionalArguments_When_TryParse_Then_ExplainsWhy(string[] args, string expected)
    {
        SetupArguments.TryParse(args, out _, out var error).ShouldBeFalse();

        error.ShouldBe(expected);
    }

    [Theory]
    [InlineData("/publish/mcp")]
    [InlineData("C:/publish/mcp")]
    [InlineData(@"publish\mcp\abc")]
    [InlineData("publish/mcp/")]
    [InlineData("publish//mcp")]
    [InlineData("../outside")]
    [InlineData("publish/../outside")]
    [InlineData(".")]
    [InlineData("publish/./mcp")]
    [InlineData("   ")]
    public void Given_InvalidMcpDirectory_When_TryParse_Then_RejectsValue(string mcpDirectory)
    {
        SetupArguments.TryParse(["codex", "--mode", "local", "--repo", "/repo", "--mcp-dir", mcpDirectory], out _, out var error)
            .ShouldBeFalse();

        error.ShouldBe("--mcp-dir must be a relative path using forward slashes.");
    }

    [Theory]
    [InlineData(new[] { "gpt", "--mode", "local", "--repo", "/repo" }, "Unknown target 'gpt'.")]
    [InlineData(new[] { "claude", "--mode", "1", "--repo", "/repo" }, "--mode must be 'local' or 'docker'.")]
    [InlineData(new[] { "claude", "--mode", "Local", "--repo", "/repo" }, "--mode must be 'local' or 'docker'.")]
    [InlineData(new[] { "claude", "--mode", "local", "--repo", "repo" }, "--repo must be an absolute path.")]
    [InlineData(new[] { "claude", "--mode", "local", "--mode", "local" }, "--repo must be an absolute path.")]
    [InlineData(new[] { "claude", "--mode", "local" }, "Expected a target and two options.")]
    public void Given_InvalidArguments_When_TryParse_Then_ExplainsWhy(string[] args, string expected)
    {
        SetupArguments.TryParse(args, out _, out var error).ShouldBeFalse();

        error.ShouldBe(expected);
    }
}
