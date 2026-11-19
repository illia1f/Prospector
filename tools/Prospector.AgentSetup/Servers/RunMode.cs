namespace Prospector.AgentSetup.Servers;

/// <summary>How the user runs Prospector. Chosen when they run setup; decides how agents start the MCP server.</summary>
internal enum RunMode
{
    /// <summary>On the host, with the .NET SDK.</summary>
    Local,

    /// <summary>In the containers defined by <c>compose.yaml</c>.</summary>
    Docker,
}
