# Getting started

One command builds Prospector, connects your agents (Claude Code and Codex) to its MCP servers and opens the web viewer.

## Quick start

Clone the repository, then run from its root:

| You're on | Run |
|---|---|
| Windows | `scripts\setup\windows.cmd docker` |
| macOS / Linux | `bash scripts/setup/macos-linux.sh docker` |

Use `local` instead of `docker` to run on the .NET SDK, or leave the mode out to be asked. Re-running is always safe:
it rebuilds, rewrites the agent configs and restarts the viewer.

On Windows you can also double-click `scripts\setup\windows.cmd`: it asks for the mode and keeps the window open at the end.
The `.cmd` wrapper runs `windows.ps1` with PowerShell's script blocking lifted for that one run, so you don't have to
change any Windows setting.

## Docker or local

| | Docker | Local |
|---|---|---|
| Needs | Docker Desktop (Compose v2) | The .NET SDK in `global.json` |
| Viewer | Container in the background, http://127.0.0.1:5181 | `dotnet run` in the foreground, http://localhost:5181 |
| MCP server | One short-lived container per agent session | `publish/mcp/` on your machine |
| Data | Docker volume `prospector_prospector-data` | `data/prospector.db` ([Data and backups](data-and-backups.md)) |
| Stop | [Teardown](#stopping): `scripts\teardown\windows.cmd` or `bash scripts/teardown/macos-linux.sh` | Ctrl+C |

The two modes keep **separate databases**. In Docker mode the viewer and the MCP server both run in containers on the
same volume: SQLite's WAL locking can't work across the boundary between your machine and Docker's VM, so a viewer in
Docker and an MCP server on the host (or the other way round) could corrupt the database. Everything is defined in
`compose.yaml` and `Dockerfile`.

## What setup does

1. Checks what the chosen mode needs and lists everything missing, with where to get it.
2. Builds: the Docker image, or `dotnet publish` of the MCP server and the config generator.
3. Writes the config of each agent it finds installed: MCP servers, tool approvals and skills. Install an agent later
   and re-run setup. Which file is written when, and where to change what goes into it:
   [Agent config](../developing/agent-config.md).
4. Creates your scout rubric from its template when you have none. It says who `/scout` looks for, so fill it in
   before the first search: [Daily workflow](daily-workflow.md#1-find-people).
5. Starts the viewer and prints how to connect your agents.

## Connecting your agents

Agents read their config when they start, so restart them after setup.

- **Claude Code:** run `claude` in the repository and trust the folder when asked, then log in to Clay under `/mcp`.
  Setup already approved `prospector` and `clay` in `.claude/settings.json`, so Claude Code doesn't ask about them.
- **Codex:** run `codex` in the repository and trust the folder when asked.

  - With the bridge, choose a workspace and approve access on the Clay sign-in page. If the browser fails to open,
    restart Codex with plaintext logging enabled. Search `codex-tui.log` for `Clay sign-in URL` and open the link on
    the next log line in a browser on the same machine while Codex is starting.
    [Codex log directory setup](https://learn.chatgpt.com/docs/config-file/config-basic#log-directory)
  - With hosted Clay, sign in with `codex mcp login clay`. To choose this connection in either run mode, append
    `--hosted-clay` to the Bash setup command or `-HostedClay` to the Windows setup command.
    See [Agent config](../developing/agent-config.md) for when setup selects hosted Clay automatically.

  If Clay refuses the connection, ask your workspace admin whether custom MCP clients are allowed under
  **Agent users → Allowed MCP clients → Unknown**. [Clay's workspace requirements](https://university.clay.com/docs/connect-to-clay-mcp#workspace-requirements)

Both agents read the repository rules in `AGENTS.md`. What to do next: [Daily workflow](daily-workflow.md).

## Stopping

| You're on | Run |
|---|---|
| Windows | `scripts\teardown\windows.cmd` |
| macOS / Linux | `bash scripts/teardown/macos-linux.sh` |

Teardown stops and removes the Docker mode containers: the viewer, plus any MCP server containers agents left behind.
**Close your agents first**: it also ends the MCP server of a running agent session. Your data stays in the volume and
the agent configs stay in place, so `setup` starts everything again. Local mode has nothing to tear down: stop the
viewer with Ctrl+C.

Plain `docker compose down` isn't enough. Agents start the MCP server with `docker compose run`, and `down` skips those
one-off containers, then fails to remove the network they still use.
