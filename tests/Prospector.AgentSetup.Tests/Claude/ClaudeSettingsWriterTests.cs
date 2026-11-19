using Prospector.AgentSetup.Claude;
using Prospector.AgentSetup.Permissions;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Tests.Claude;

public sealed class ClaudeSettingsWriterTests
{
    [Fact]
    public void Given_RulesOnEveryList_When_Write_Then_PassesEveryRuleThroughAndAddsTheGuardsAndServerApprovals()
    {
        var permissions = new AgentPermissions(
            Allow: ["mcp__clay__search-contacts", "Bash(git status)"],
            Ask: ["mcp__clay__run_subroutine"],
            Deny: ["mcp__clay__add-contact-data-points"]);

        var json = ClaudeSettingsWriter.Write(permissions, Servers);

        json.ShouldBe(
            """
            {
              "permissions": {
                "blockWritesOutsideWorkingDirectories": true,
                "allow": [
                  "mcp__clay__search-contacts",
                  "Bash(git status)"
                ],
                "ask": [
                  "mcp__clay__run_subroutine"
                ],
                "deny": [
                  "mcp__clay__add-contact-data-points"
                ]
              },
              "sandbox": {
                "enabled": true
              },
              "enabledMcpjsonServers": [
                "prospector",
                "clay"
              ]
            }

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Given_NoPermissions_When_Write_Then_StillWritesTheGuards()
    {
        var json = ClaudeSettingsWriter.Write(AgentPermissions.None, Servers);

        json.ShouldContain("\"blockWritesOutsideWorkingDirectories\": true", Case.Sensitive);
        json.ShouldContain("\"sandbox\": {\n    \"enabled\": true", Case.Sensitive);
        json.ShouldContain("\"allow\": []", Case.Sensitive);
    }

    [Fact]
    public void Given_AnyPermissions_When_Write_Then_DoesNotBlockReadsOutsideTheRepository()
    {
        var json = ClaudeSettingsWriter.Write(AgentPermissions.None, Servers);

        json.ShouldNotContain("blockReadsOutsideWorkingDirectories", Case.Sensitive);
    }

    #region Initialization

    private static readonly IReadOnlyList<McpServer> Servers =
        ServerCatalog.GetServers(RunMode.Docker, RepoRoot.TryParse(@"C:\Users\me\Prospector")!);

    #endregion
}
