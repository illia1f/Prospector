using System.Diagnostics.CodeAnalysis;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.CommandLine;

/// <summary>The command line: <c>&lt;target&gt; --mode &lt;local|docker&gt; --repo &lt;absolute path&gt;</c>; <see cref="Usage"/> lists the targets.</summary>
internal sealed record SetupArguments(ConfigTarget Target, RunMode Mode, RepoRoot Repo)
{
    public const string Usage =
        "Usage: Prospector.AgentSetup <agents|claude|claude-settings|codex> --mode <local|docker> --repo <absolute repository path>\n" +
        "  agents           prints .agents/mcp.json (same shape as .mcp.json)\n" +
        "  claude           prints .mcp.json\n" +
        "  claude-settings  prints .claude/settings.json; reads .agents/permissions.json from stdin\n" +
        "  codex            prints .codex/config.toml; reads .agents/permissions.json from stdin";

    public static bool TryParse(
        IReadOnlyList<string> args,
        [NotNullWhen(true)] out SetupArguments? arguments,
        [NotNullWhen(false)] out string? error)
    {
        arguments = null;
        if (args.Count != 5)
        {
            error = "Expected a target and two options.";
            return false;
        }

        var target = ParseTarget(args[0]);
        var options = new Dictionary<string, string>(StringComparer.Ordinal) { [args[1]] = args[2], [args[3]] = args[4] };
        var mode = options.TryGetValue("--mode", out var modeText) ? ParseMode(modeText) : null;
        var repo = options.TryGetValue("--repo", out var repoText) ? RepoRoot.TryParse(repoText) : null;

        error = (target, mode, repo) switch
        {
            (null, _, _) => $"Unknown target '{args[0]}'.",
            (_, null, _) => "--mode must be 'local' or 'docker'.",
            (_, _, null) => "--repo must be an absolute path.",
            _ => null,
        };

        if (error is not null)
        {
            return false;
        }

        arguments = new(target!.Value, mode!.Value, repo!);
        return true;
    }

    private static ConfigTarget? ParseTarget(string text) => text switch
    {
        "agents" => ConfigTarget.Agents,
        "claude" => ConfigTarget.Claude,
        "claude-settings" => ConfigTarget.ClaudeSettings,
        "codex" => ConfigTarget.Codex,
        _ => null,
    };

    private static RunMode? ParseMode(string text) => text switch
    {
        "local" => RunMode.Local,
        "docker" => RunMode.Docker,
        _ => null,
    };
}
