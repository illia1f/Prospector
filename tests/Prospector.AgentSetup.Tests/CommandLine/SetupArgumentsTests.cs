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
