namespace Prospector.AgentSetup.Servers;

/// <summary>
/// The repository's absolute path on the host, where agents start the MCP server. Parsed by hand instead of with
/// <see cref="Path"/>: in Docker mode this tool runs on Linux but receives the Windows path of the host.
/// </summary>
internal sealed record RepoRoot
{
    private RepoRoot(string value) => Value = value;

    /// <summary>The path without a trailing slash, using forward slashes on Windows too: <c>C:/Users/me/Prospector</c>.</summary>
    public string Value { get; }

    /// <summary>Accepts a Windows drive path (<c>C:\…</c> or <c>C:/…</c>) or a POSIX path (<c>/…</c>); otherwise null.</summary>
    public static RepoRoot? TryParse(string path)
    {
        if (IsWindowsDrivePath(path))
        {
            // dotnet.exe and docker.exe accept forward slashes, and those need no escaping in JSON or TOML.
            return new(path.Replace('\\', '/').TrimEnd('/'));
        }

        // A backslash is a legal file-name character on POSIX, so these paths stay as they are.
        return path.StartsWith('/') ? new(path.TrimEnd('/')) : null;
    }

    /// <summary>A path inside the repository. <paramref name="relativePath"/> uses forward slashes.</summary>
    public string Combine(string relativePath) => $"{Value}/{relativePath}";

    private static bool IsWindowsDrivePath(string path) =>
        path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] is '\\' or '/';
}
