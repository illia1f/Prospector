using System.Text.Json;
using Prospector.AgentSetup.Permissions;

namespace Prospector.AgentSetup.Tests.Permissions;

public sealed class AgentPermissionsTests
{
    [Fact]
    public void Given_SettingsWithRules_When_Parse_Then_ReadsAllThreeLists()
    {
        var permissions = AgentPermissions.Parse("""
            {
              "permissions": {
                "allow": ["mcp__clay__search-contacts", "Bash(git status)"],
                "ask": ["mcp__clay__run_subroutine"],
                "deny": ["mcp__prospector__evaluate_prospect"]
              },
              "sandbox": { "enabled": true }
            }
            """);

        permissions.Allow.ShouldBe(["mcp__clay__search-contacts", "Bash(git status)"]);
        permissions.Ask.ShouldBe(["mcp__clay__run_subroutine"]);
        permissions.Deny.ShouldBe(["mcp__prospector__evaluate_prospect"]);
    }

    [Fact]
    public void Given_PermissionsWithoutLists_When_Parse_Then_ReturnsEmptyLists()
    {
        var permissions = AgentPermissions.Parse("""{ "permissions": {} }""");

        permissions.Allow.ShouldBeEmpty();
        permissions.Ask.ShouldBeEmpty();
        permissions.Deny.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("{ \"permissions\": ")]
    [InlineData("[]")]
    public void Given_MalformedSettings_When_Parse_Then_Throws(string json)
    {
        Should.Throw<JsonException>(() => AgentPermissions.Parse(json));
    }

    // Each of these would silently drop rules if it were read as "no rules".
    [Theory]
    [InlineData("")]
    [InlineData("   \n")]
    [InlineData("""{ "sandbox": { "enabled": true } }""")]
    [InlineData("""{ "permissions": [] }""")]
    [InlineData("""{ "permissions": { "allow": "not-a-list" } }""")]
    [InlineData("""{ "permissions": { "deny": "mcp__clay" } }""")]
    [InlineData("""{ "permissions": { "ask": ["mcp__clay__x", 1] } }""")]
    [InlineData("""{ "permissions": { "allow": [], "denny": ["mcp__clay"] } }""")]
    public void Given_RulesInTheWrongShape_When_Parse_Then_Throws(string json)
    {
        Should.Throw<JsonException>(() => AgentPermissions.Parse(json));
    }
}
