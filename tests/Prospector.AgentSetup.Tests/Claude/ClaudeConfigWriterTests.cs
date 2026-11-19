using Prospector.AgentSetup.Claude;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Tests.Claude;

public sealed class ClaudeConfigWriterTests
{
    [Fact]
    public void Given_DockerMode_When_Write_Then_WritesBothServers()
    {
        var servers = ServerCatalog.GetServers(RunMode.Docker, RepoRoot.TryParse(@"C:\Users\me\Prospector")!);

        var json = ClaudeConfigWriter.Write(servers);

        json.ShouldBe(
            """
            {
              "mcpServers": {
                "prospector": {
                  "command": "docker",
                  "args": [
                    "compose",
                    "-f",
                    "C:/Users/me/Prospector/compose.yaml",
                    "run",
                    "--rm",
                    "-T",
                    "mcp"
                  ]
                },
                "clay": {
                  "type": "http",
                  "url": "https://api.clay.com/v3/mcp"
                }
              }
            }

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Given_NonAsciiPath_When_Write_Then_EscapesItSoTheOutputIsAscii()
    {
        var servers = ServerCatalog.GetServers(RunMode.Local, RepoRoot.TryParse("/home/Ілля/Prospector")!);

        var json = ClaudeConfigWriter.Write(servers);

        json.ShouldContain(@"/home/\u0406\u043B\u043B\u044F/Prospector/publish/mcp/Prospector.Mcp.dll", Case.Sensitive);
        json.ShouldAllBe(c => char.IsAscii(c));
    }
}
