using System.Diagnostics.CodeAnalysis;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.CommandLine;

/// <summary>
/// Parses the options for the targets listed in <see cref="Usage"/>.
/// </summary>
internal sealed record SetupArguments(ConfigTarget Target, RunMode Mode, RepoRoot Repo, bool UseHostedClay, string? McpDirectory)
{
    private const string HostedClayOption = "--hosted-clay";
    private const string McpDirectoryOption = "--mcp-dir";

    public const string Usage =
        "Usage: Prospector.AgentSetup <agents|claude|claude-settings|codex> --mode <local|docker> --repo <absolute repository path>\n" +
        "  agents           prints .agents/mcp.json (same shape as .mcp.json)\n" +
        "  claude           prints .mcp.json\n" +
        "  claude-settings  prints .claude/settings.json; reads .agents/permissions.json from stdin\n" +
        "  codex            prints .codex/config.toml; reads .agents/permissions.json from stdin\n" +
        $"                   append {HostedClayOption} to connect to Clay over HTTP\n" +
        $"  {McpDirectoryOption} <relative path>  uses the specified host MCP publish directory";

    public static bool TryParse(
        IReadOnlyList<string> args,
        [NotNullWhen(true)] out SetupArguments? arguments,
        [NotNullWhen(false)] out string? error)
    {
        arguments = null;
        if (args.Count < 5)
        {
            error = "Expected a target and two options.";
            return false;
        }

        var useHostedClay = false;
        string? mcpDirectory = null;
        for (var index = 5; index < args.Count; index++)
        {
            switch (args[index])
            {
                case HostedClayOption when !useHostedClay:
                    useHostedClay = true;
                    break;
                case McpDirectoryOption when mcpDirectory is null:
                    if (index + 1 >= args.Count || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        error = $"{McpDirectoryOption} requires a relative path.";
                        return false;
                    }

                    mcpDirectory = args[++index];
                    if (!IsValidMcpDirectory(mcpDirectory))
                    {
                        error = $"{McpDirectoryOption} must be a relative path using forward slashes.";
                        return false;
                    }

                    break;
                default:
                    error = $"Invalid or repeated option '{args[index]}'.";
                    return false;
            }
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
            _ when useHostedClay && target != ConfigTarget.Codex => $"{HostedClayOption} requires the Codex target.",
            _ => null,
        };

        if (error is not null)
        {
            return false;
        }

        arguments = new(target!.Value, mode!.Value, repo!, useHostedClay, mcpDirectory);
        return true;
    }

    private static bool IsValidMcpDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            path.StartsWith('/') || path.EndsWith('/') ||
            path.Contains('\\', StringComparison.Ordinal) ||
            path.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var segment in path.Split('/'))
        {
            if (string.IsNullOrWhiteSpace(segment) || segment is "." or "..")
            {
                return false;
            }
        }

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
