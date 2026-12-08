using Prospector.Application;
using Prospector.Infrastructure;
using Prospector.Mcp.Clay;
using Prospector.Mcp.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args is ["--clay-bridge", var endpoint])
{
    return await ClayBridge.RunAsync(new Uri(endpoint));
}

if (args is ["--check-clay-credential-store"])
{
    return OperatingSystem.IsLinux() && ClayLinuxSecretService.HasUnlockedDefaultCollection() ? 0 : 1;
}

// Content root = the app folder (for appsettings.json): Claude Code starts this server from the repository root.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// stdout carries the MCP protocol, so every log line goes to stderr.
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

// No accept / reject / snooze tools on purpose: those decisions are mine, made in the web app.
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<SearchTools>(ToolJson.Options)
    .WithTools<ProspectTools>(ToolJson.Options)
    .WithTools<PeopleTools>(ToolJson.Options);

var host = builder.Build();
await host.Services.InitializeDatabaseAsync();
await host.RunAsync();
return 0;
