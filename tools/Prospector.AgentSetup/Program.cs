using System.Text;
using System.Text.Json;
using Prospector.AgentSetup.Claude;
using Prospector.AgentSetup.Codex;
using Prospector.AgentSetup.CommandLine;
using Prospector.AgentSetup.Permissions;
using Prospector.AgentSetup.Servers;

// Prints one agent config file to stdout; scripts/setup/ writes it to the agent's file.
// Exit codes: 0 printed, 1 unreadable or unusable permissions, 2 bad arguments.

if (!SetupArguments.TryParse(args, out var arguments, out var error))
{
    Console.Error.WriteLine(error);
    Console.Error.WriteLine(SetupArguments.Usage);
    return 2;
}

var servers = ServerCatalog.GetServers(
    arguments.Mode, arguments.Repo, arguments.Target, arguments.UseHostedClay, arguments.McpDirectory);

// .agents/mcp.json uses the same mcpServers shape as Claude Code's .mcp.json.
if (arguments.Target is ConfigTarget.Claude or ConfigTarget.Agents)
{
    Console.Out.Write(ClaudeConfigWriter.Write(servers));
    return 0;
}

AgentPermissions permissions;
try
{
    // Read stdin as UTF-8 bytes: the console code page is unreliable on Windows when input is redirected.
    using var stdin = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    permissions = AgentPermissions.Parse(stdin.ReadToEnd());
}
catch (JsonException exception)
{
    Console.Error.WriteLine($"Can't read .agents/permissions.json from stdin: {exception.Message}");
    return 1;
}

try
{
    Console.Out.Write(arguments.Target is ConfigTarget.ClaudeSettings
        ? ClaudeSettingsWriter.Write(permissions, servers)
        : CodexConfigWriter.Write(servers, permissions));
    return 0;
}
catch (NotSupportedException exception)
{
    Console.Error.WriteLine($"Can't use .agents/permissions.json: {exception.Message}");
    return 1;
}
