using Prospector.AgentSetup.Permissions;

namespace Prospector.AgentSetup.Tests.Permissions;

public sealed class ToolPolicyTests
{
    [Fact]
    public void Given_ToolRulesOnEveryList_When_Create_Then_SplitsThemByList()
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions(
            Allow: ["mcp__clay__search-contacts", "mcp__clay__get-task"],
            Ask: ["mcp__clay__run_subroutine"],
            Deny: ["mcp__clay__add-contact-data-points"]));

        policy.AllowedTools.ShouldBe(["search-contacts", "get-task"]);
        policy.AskTools.ShouldBe(["run_subroutine"]);
        policy.DeniedTools.ShouldBe(["add-contact-data-points"]);
        policy.ServerAllowed.ShouldBeFalse();
        policy.ServerDenied.ShouldBeFalse();
    }

    [Fact]
    public void Given_ToolOnSeveralLists_When_Create_Then_FollowsClaudePrecedence()
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions(
            Allow: ["mcp__clay__a", "mcp__clay__b", "mcp__clay__c"],
            Ask: ["mcp__clay__a", "mcp__clay__b"],
            Deny: ["mcp__clay__a"]));

        policy.DeniedTools.ShouldBe(["a"]);
        policy.AskTools.ShouldBe(["b"]);
        policy.AllowedTools.ShouldBe(["c"]);
    }

    [Theory]
    [InlineData("mcp__clay")]
    [InlineData("mcp__clay__*")]
    public void Given_ServerRuleOnAllow_When_Create_Then_AllowsTheWholeServer(string rule)
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions([rule], [], []));

        policy.ServerAllowed.ShouldBeTrue();
        policy.AllowedTools.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("mcp__clay")]
    [InlineData("mcp__clay__*")]
    public void Given_ServerRuleOnDeny_When_Create_Then_DeniesTheWholeServer(string rule)
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions([], [], [rule]));

        policy.ServerDenied.ShouldBeTrue();
    }

    [Fact]
    public void Given_ServerAllowedButAlsoAsked_When_Create_Then_StillPrompts()
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions(["mcp__clay"], ["mcp__clay__*"], []));

        policy.ServerAllowed.ShouldBeFalse();
    }

    [Theory]
    [InlineData("mcp__clay")]
    [InlineData("mcp__clay__*")]
    public void Given_ServerOnAskAndToolOnAllow_When_Create_Then_TheToolStillPrompts(string serverRule)
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions(["mcp__clay__search-contacts"], [serverRule], []));

        policy.AllowedTools.ShouldBeEmpty();
        policy.ServerAllowed.ShouldBeFalse();
    }

    // Codex lists tools by exact name, so a pattern would be written out as a tool that doesn't exist.
    [Theory]
    [InlineData("allow")]
    [InlineData("ask")]
    [InlineData("deny")]
    public void Given_WildcardToolRule_When_Create_Then_Throws(string list)
    {
        string[] rule = ["mcp__clay__add-*"];
        var permissions = new AgentPermissions(
            Allow: list == "allow" ? rule : [],
            Ask: list == "ask" ? rule : [],
            Deny: list == "deny" ? rule : []);

        Should.Throw<NotSupportedException>(() => ToolPolicy.Create("clay", permissions))
            .Message.ShouldContain("mcp__clay__add-*", Case.Sensitive);
    }

    [Fact]
    public void Given_OtherServersAndNonMcpRules_When_Create_Then_IgnoresThem()
    {
        var policy = ToolPolicy.Create("clay", new AgentPermissions(
            Allow: ["mcp__prospector__find_people", "mcp__claymore__x", "Bash(npm test)", "mcp__clay"],
            Ask: [],
            Deny: ["mcp__prospector"]));

        policy.AllowedTools.ShouldBeEmpty();
        policy.ServerDenied.ShouldBeFalse();
        policy.ServerAllowed.ShouldBeTrue();
    }
}
