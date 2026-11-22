<#
.SYNOPSIS
Stops what scripts\setup\ started in Docker mode: the viewer and any MCP server containers agents left behind.

.DESCRIPTION
Docs: docs/guide/using/getting-started.md. Your data stays in the Docker volume, and the agent configs setup wrote stay
in place. Local mode has nothing to tear down: stop its viewer with Ctrl+C. Works with Windows PowerShell 5.1 and 7.

.EXAMPLE
scripts\teardown\windows.cmd
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host 'Docker is not installed: nothing to stop.'
    exit 0
}

Push-Location (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
try {
    Write-Host "`n==> Stopping Prospector's containers (your data stays in the Docker volume)" -ForegroundColor Cyan

    # The project name comes from compose.yaml's `name:`, so it is defined in one place.
    $project = (docker compose config --format json | ConvertFrom-Json).name
    if ($LASTEXITCODE -ne 0) { throw 'Reading compose.yaml failed (output above).' }

    # `docker compose down` skips one-off containers from `docker compose run`, which is how agents start the MCP
    # server, so remove those by label first. Close your agents before this: it ends their MCP server.
    $oneOff = @(docker ps -aq --filter "label=com.docker.compose.project=$project" --filter 'label=com.docker.compose.oneoff=True')
    if ($LASTEXITCODE -ne 0) { throw 'Docker is installed but not answering. Start Docker Desktop and run teardown again.' }
    if ($oneOff.Count -gt 0) {
        docker rm -f $oneOff | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Removing the MCP server containers failed (output above).' }
        Write-Host "  removed $($oneOff.Count) MCP server container(s)"
    }

    docker compose down --remove-orphans
    if ($LASTEXITCODE -ne 0) { throw 'docker compose down failed (output above).' }
    Write-Host "`nProspector is stopped. Start it again with: scripts\setup\windows.cmd docker" -ForegroundColor Green
}
finally {
    Pop-Location
}
