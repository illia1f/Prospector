# syntax=docker/dockerfile:1
# One image for the web viewer, the MCP server and the agent-config generator; compose.yaml picks which one runs.
# The 11.0 tags follow the SDK major in global.json (Docker can't read that file): change both together.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo

# Project files first, so the restore layer stays cached until a dependency changes.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY --parents src/*/*.csproj tools/*/*.csproj ./
RUN dotnet restore src/Prospector.Web/Prospector.Web.csproj \
 && dotnet restore src/Prospector.Mcp/Prospector.Mcp.csproj \
 && dotnet restore tools/Prospector.AgentSetup/Prospector.AgentSetup.csproj

COPY src/ src/
COPY tools/ tools/
RUN dotnet publish src/Prospector.Web/Prospector.Web.csproj -c Release --no-restore -o /app/web \
 && dotnet publish src/Prospector.Mcp/Prospector.Mcp.csproj -c Release --no-restore -o /app/mcp \
 && dotnet publish tools/Prospector.AgentSetup/Prospector.AgentSetup.csproj -c Release --no-restore -o /app/setup

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app ./

# An absolute path skips the search for Prospector.slnx, which isn't in the image (docs/guide/using/data-and-backups.md).
ENV Database__FilePath=/data/prospector.db \
    Database__BackupDirectory=/data/backups

# A new named volume copies the ownership of the folder it mounts over, so the non-root user can write the database.
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID

CMD ["dotnet", "/app/web/Prospector.Web.dll"]
