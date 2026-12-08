<#
.SYNOPSIS
Spins up Prospector: checks prerequisites, builds, writes MCP configs and skill links for the agents found on PATH, starts the web viewer.

.DESCRIPTION
Docs: docs/guide/using/getting-started.md. Works with Windows PowerShell 5.1 and PowerShell 7.

.PARAMETER HostedClay
Connects Codex directly to hosted Clay in either run mode.

.EXAMPLE
scripts\setup\windows.cmd docker
The usual entry point: the wrapper runs this script with -ExecutionPolicy Bypass for that one run.
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet('docker', 'local', '')]
    [string]$Mode = '',

    [switch]$HostedClay
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$Utf8 = New-Object System.Text.UTF8Encoding $false
# Text piped into native programs uses this encoding; Windows PowerShell 5.1 defaults to ASCII.
$OutputEncoding = $Utf8

function Write-Step([string]$Message) { Write-Host "`n==> $Message" -ForegroundColor Cyan }

function Test-OnPath([string]$Name) { [bool](Get-Command $Name -ErrorAction SilentlyContinue) }

# An agent counts as installed when it's on PATH or its home folder (~\.claude, ~\.codex) exists. The folder check
# catches installs that only a PowerShell profile exposes: windows.cmd runs PowerShell with -NoProfile.
function Test-Agent([ValidateSet('claude', 'codex')][string]$Name) {
    (Test-OnPath $Name) -or (Test-Path (Join-Path $HOME ".$Name"))
}

# True when the native command exits 0. Output is discarded; stderr must not trip ErrorActionPreference=Stop.
function Test-Native([scriptblock]$Command) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        & $Command *> $null
        return $LASTEXITCODE -eq 0
    }
    catch {
        return $false
    }
    finally {
        $ErrorActionPreference = $previous
    }
}

function Assert-Native([string]$Failure) {
    if ($LASTEXITCODE -ne 0) { throw $Failure }
}

function Select-Mode {
    if ($Mode) { return $Mode }
    # [string]: without a console (stdin at EOF) Read-Host returns an empty pipeline, and switch would then run no branch.
    $answer = [string](Read-Host 'Run Prospector with [1] Docker or [2] the local .NET SDK?')
    switch ($answer) {
        { $_ -in '1', 'docker' } { return 'docker' }
        { $_ -in '2', 'local' } { return 'local' }
        default { throw 'Usage: scripts\setup\windows.cmd [docker|local] [-HostedClay]' }
    }
}

function Assert-Prerequisites {
    Write-Step "Checking prerequisites ($Mode mode)"
    $missing = @()
    if ($Mode -eq 'docker') {
        if (-not (Test-OnPath 'docker')) {
            $missing += 'Docker: install Docker Desktop from https://docs.docker.com/get-docker/'
        }
        elseif (-not (Test-Native { docker info })) {
            $missing += 'Docker is installed but not running: start Docker Desktop, then run setup again'
        }
        elseif (-not (Test-Native { docker compose version })) {
            $missing += 'Docker Compose v2: https://docs.docker.com/compose/install/'
        }
    }
    else {
        # Run from the repository root, `dotnet --version` fails unless an SDK matching global.json is installed.
        if (-not (Test-OnPath 'dotnet') -or -not (Test-Native { dotnet --version })) {
            $sdk = (Get-Content (Join-Path $RepoRoot 'global.json') -Raw | ConvertFrom-Json).sdk.version
            $missing += ".NET SDK $sdk or a later patch of it (see global.json): https://dot.net/download"
        }
    }

    if (-not (Test-Agent 'claude') -and -not (Test-Agent 'codex')) {
        Write-Warning 'Neither Claude Code nor Codex is installed. The viewer still runs; install one to use the MCP servers.'
    }

    if ($missing.Count -gt 0) {
        Write-Host "Missing prerequisites for $Mode mode:" -ForegroundColor Red
        $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
        exit 1
    }
}

function Invoke-Build {
    if ($Mode -eq 'docker') {
        Write-Step 'Building the Docker image (the first build takes a few minutes)'
        docker compose build
        Assert-Native 'The Docker build failed (output above).'
    }
    else {
        Write-Step 'Publishing the MCP server and the config generator'
        Publish-HostMcp
        dotnet publish tools/Prospector.AgentSetup -c Release -o publish/setup
        Assert-Native 'Publishing the config generator failed (output above).'
    }
}

# Running agents can hold the DLLs open. Point new configs to a fresh copy after publish succeeds.
function Publish-HostMcp {
    $directory = "publish/mcp/$([Guid]::NewGuid().ToString('N'))"
    try {
        dotnet publish src/Prospector.Mcp -c Release -o $directory
        Assert-Native 'Publishing the host MCP server failed (output above).'
    }
    catch {
        Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $directory
        throw
    }
    $script:McpDirectory = $directory
}

# Returns one config; the claude-settings and codex configs read the shared tool approvals on stdin.
function Invoke-Generator([ValidateSet('agents', 'claude', 'claude-settings', 'codex')][string]$Target, [string[]]$Options = @()) {
    $permissions = ''
    if ($Target -in 'claude-settings', 'codex') {
        $permissionsPath = Join-Path $RepoRoot '.agents\permissions.json'
        # The file is committed, so a missing one is a broken checkout. Stop: a config written without it would let
        # tools that spend credits run unasked.
        if (-not (Test-Path $permissionsPath)) { throw '.agents\permissions.json is missing. Restore it: git restore .agents/permissions.json' }
        $permissions = [IO.File]::ReadAllText($permissionsPath)
    }

    if ($script:McpDirectory) {
        $Options += @('--mcp-dir', $script:McpDirectory)
    }
    if ($Mode -eq 'docker') {
        $lines = $permissions | docker compose run --rm -T setup $Target --mode docker --repo $RepoRoot @Options
    }
    else {
        $lines = $permissions | dotnet publish/setup/Prospector.AgentSetup.dll $Target --mode local --repo $RepoRoot @Options
    }
    Assert-Native "Generating the $Target config failed (output above)."

    # The generator prints ASCII only, so the console code page can't garble it.
    return ($lines -join "`n") + "`n"
}

# Writes the file only after the generator succeeded, so a failure never leaves a half-written config.
function Write-AgentConfig([string]$Target, [string]$RelativePath, [string[]]$Options = @()) {
    $content = Invoke-Generator $Target $Options
    $path = Join-Path $RepoRoot $RelativePath
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
    # UTF-8 without a BOM: Windows PowerShell's Out-File would write UTF-16, which agents can't parse.
    [IO.File]::WriteAllText($path, $content, $Utf8)
    Write-Host "  wrote $RelativePath"
}

function Test-Link([IO.FileSystemInfo]$Item) {
    [bool]($Item.Attributes -band [IO.FileAttributes]::ReparsePoint)
}

# Marks the SKILL.md files setup writes, so a re-run can tell them from skills someone created in .claude\skills.
$GeneratedSkillMarker = '<!-- Generated by scripts/setup.* from .agents/skills. Edit the skill there, not here. -->'

# Claude Code reads skills only from .claude\skills; Codex reads .agents\skills, the one source. For each skill, setup
# writes .claude\skills\<name>\SKILL.md with the source's frontmatter, which Claude Code needs to list the skill, and
# an @ reference that attaches the source SKILL.md when the skill runs. The body is never copied, so edits to it apply
# at once; re-run setup after adding or removing a skill or changing its frontmatter.
# The reference is relative to the stub through ${CLAUDE_SKILL_DIR}, which Claude Code substitutes before resolving @.
# A plain relative @ path resolves from the session's folder instead, so it breaks when Claude starts in a subfolder.
# Quoted because an unquoted @ path ends at the first space, and the substituted folder may contain one.
function Sync-ClaudeSkills {
    $source = Join-Path $RepoRoot '.agents\skills'
    $target = Join-Path $RepoRoot '.claude\skills'
    New-Item -ItemType Directory -Force -Path $target | Out-Null

    foreach ($entry in @(Get-ChildItem -Force $target)) {
        $skillFile = Join-Path $entry.FullName 'SKILL.md'
        if (Test-Link $entry) {
            # A link from older setups. Deletes only the link: Remove-Item -Recurse on a junction empties its target
            # in Windows PowerShell 5.1.
            $entry.Delete()
        }
        elseif ((Test-Path $skillFile) -and (Select-String -Path $skillFile -SimpleMatch $GeneratedSkillMarker -Quiet)) {
            Remove-Item -Recurse -Force $entry.FullName
        }
        else {
            Write-Warning ".claude\skills\$($entry.Name) wasn't written by setup: left alone. Move it to .agents\skills so both agents get it."
        }
    }

    foreach ($skill in @(Get-ChildItem -Directory $source)) {
        $sourceFile = Join-Path $skill.FullName 'SKILL.md'
        $stubFolder = Join-Path $target $skill.Name
        if (-not (Test-Path $sourceFile) -or (Test-Path $stubFolder)) { continue }

        # The frontmatter is the block between the first two --- lines, when the file starts with one.
        $lines = [IO.File]::ReadAllLines($sourceFile)
        $end = if ($lines.Count -gt 0 -and $lines[0] -eq '---') { [Array]::IndexOf($lines, '---', 1) } else { -1 }
        $frontmatter = if ($end -gt 0) { ($lines[0..$end] -join "`n") + "`n" } else { '' }

        New-Item -ItemType Directory -Path $stubFolder | Out-Null
        $reference = '@"${CLAUDE_SKILL_DIR}/../../../.agents/skills/' + $skill.Name + '/SKILL.md"'
        $stub = $frontmatter + $GeneratedSkillMarker + "`n" + $reference + "`n"
        [IO.File]::WriteAllText((Join-Path $stubFolder 'SKILL.md'), $stub, $Utf8)
    }
    Write-Host '  wrote .claude\skills entries that reference .agents\skills'
}

# Claude Code reads AGENTS.md by itself only from v2.1.277, and only while no CLAUDE.md or CLAUDE.local.md exists.
# An @AGENTS.md import works in every version and keeps working when someone adds a CLAUDE.local.md.
# Created only when missing: an existing CLAUDE.md may hold someone's own additions below the import.
function Write-ClaudeMd {
    $path = Join-Path $RepoRoot 'CLAUDE.md'
    if (-not (Test-Path $path)) {
        [IO.File]::WriteAllText($path, "@AGENTS.md`n", $Utf8)
        Write-Host '  wrote CLAUDE.md (imports AGENTS.md)'
    }
    elseif (-not (Select-String -Path $path -SimpleMatch '@AGENTS.md' -Quiet)) {
        Write-Warning "CLAUDE.md doesn't import AGENTS.md: left alone. Add the line @AGENTS.md so Claude Code reads the repository rules."
    }
}

# The scout rubric is personal, so git ignores it and only its template is committed.
# Created only when missing: the copy is then filled in by hand.
function Copy-ScoutRubric {
    $folder = Join-Path $RepoRoot '.agents\skills\scout\rubrics'
    $rubric = Join-Path $folder 'default.md'
    if (-not (Test-Path $rubric)) {
        Copy-Item (Join-Path $folder 'default.example.md') $rubric
        Write-Host '  wrote .agents\skills\scout\rubrics\default.md from default.example.md: fill in its TODO(you) lines before /scout'
    }
}

# .agents\skills and .agents\permissions.json are committed. .agents\mcp.json is written on every run, for the chosen mode; the agent-specific
# files only for installed agents.
function Write-AgentConfigs {
    $script:HostedClayOption = @()
    Write-Step "Writing agent configs ($Mode mode)"
    Write-AgentConfig 'agents' '.agents\mcp.json'
    Copy-ScoutRubric

    if (Test-Agent 'claude') {
        Write-AgentConfig 'claude' '.mcp.json'
        Write-AgentConfig 'claude-settings' '.claude\settings.json'
        Sync-ClaudeSkills
        Write-ClaudeMd
    }
    else {
        Write-Host '  Claude Code not found (no claude on PATH, no ~\.claude): skipped .mcp.json, .claude\settings.json, .claude\skills and CLAUDE.md'
    }

    if (Test-Agent 'codex') {
        if ($HostedClay) {
            $script:HostedClayOption = @('--hosted-clay')
        }
        elseif ($Mode -eq 'docker') {
            if ((Test-OnPath 'dotnet') -and (Test-Native { dotnet --version })) {
                Write-Step 'Publishing the host Clay MCP bridge for Codex'
                try {
                    Publish-HostMcp
                }
                catch {
                    Write-Warning "Using hosted Clay for Codex. $($_.Exception.Message) Fix the publish error and rerun setup to use the bridge."
                    $script:HostedClayOption = @('--hosted-clay')
                }
            }
            else {
                Write-Warning 'Using hosted Clay for Codex. Install the .NET SDK from global.json on the host and rerun setup to use the bridge.'
                $script:HostedClayOption = @('--hosted-clay')
            }
        }
        Write-AgentConfig 'codex' '.codex\config.toml' $script:HostedClayOption
        # Codex reads .agents\skills itself. Older setups linked or copied skills here, which loads them twice.
        # Only a link is removed: a real folder can't be told from skills someone wrote there, and it is gitignored.
        $legacy = Get-Item -Force -ErrorAction SilentlyContinue (Join-Path $RepoRoot '.codex\skills')
        if ($legacy -and (Test-Link $legacy)) {
            $legacy.Delete()
            Write-Host '  removed the old .codex\skills link'
        }
        elseif ($legacy) {
            Write-Warning ".codex\skills exists and wasn't removed. If it is an old copy of .agents\skills, delete it; otherwise move its skills to .agents\skills."
        }
    }
    else {
        Write-Host '  Codex not found (no codex on PATH, no ~\.codex): skipped .codex\config.toml'
    }
}

function Wait-Viewer([string]$Url) {
    Write-Host "  waiting for $Url " -NoNewline
    for ($i = 0; $i -lt 60; $i++) {
        try {
            Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 2 | Out-Null
            Write-Host 'up'
            return
        }
        catch [System.Net.WebException] {
            # Any HTTP answer, even an error page, means the app is up; the port itself opens before the app does.
            if ($_.Exception.Response) { Write-Host 'up'; return }
        }
        Write-Host '.' -NoNewline
        Start-Sleep -Seconds 1
    }
    throw "The viewer didn't answer within 60 s. Check its log: docker compose logs web"
}

function Write-Summary([string]$Url, [string]$Stop) {
    Write-Host "`nProspector is ready." -ForegroundColor Green
    Write-Host "  Viewer       $Url"
    if (Test-Agent 'claude') {
        Write-Host '  Claude Code  run `claude` here, then log in to clay under /mcp'
    }
    if (Test-Agent 'codex') {
        if ($script:HostedClayOption) {
            Write-Host '  Codex        run `codex` here and trust the folder, then run `codex mcp login clay` to sign in'
        }
        else {
            Write-Host '  Codex        run `codex` here, trust the folder, and approve Clay in your browser when prompted'
        }
    }
    Write-Host "  Stop         $Stop"
}

function Start-Viewer {
    if ($Mode -eq 'docker') {
        Write-Step 'Starting the viewer'
        docker compose up -d web
        Assert-Native 'Starting the viewer failed (output above).'
        $url = 'http://' + (docker compose port web 8080 | Select-Object -First 1)
        Wait-Viewer $url
        Write-Summary $url 'scripts\teardown\windows.cmd   (your data stays in the Docker volume)'
        Start-Process $url
    }
    else {
        Write-Summary 'http://localhost:5181 (opens by itself)' 'Ctrl+C'
        Write-Step 'Starting the viewer'
        dotnet run --project src/Prospector.Web --launch-profile http
    }
}

Push-Location $RepoRoot
try {
    $script:McpDirectory = $null
    $Mode = Select-Mode
    Assert-Prerequisites
    Invoke-Build
    Write-AgentConfigs
    Start-Viewer
}
finally {
    Pop-Location
}
