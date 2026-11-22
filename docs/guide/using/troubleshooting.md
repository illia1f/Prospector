# Troubleshooting

Problems with setup, the two run modes and the agents ([Getting started](getting-started.md)).

| Symptom | Fix |
|---|---|
| "running scripts is disabled on this system" | You ran `windows.ps1` directly. Run `scripts\setup\windows.cmd` instead. |
| Linux: "Docker is running but your user may not use it", or setup refuses to run with sudo | Add yourself to the `docker` group: `sudo usermod -aG docker $USER`, then log out and back in. Setup runs as you, not root: agents start the MCP server as you, and files written by root block later runs. |
| Local mode: publishing the MCP server fails, a file is in use | An agent is running the server and Windows locks `publish/mcp`. Close the agent and run setup again. |
| Port 5181 is already in use | The other mode's viewer is still running. Stop a local one with Ctrl+C, a Docker one with [teardown](getting-started.md#stopping). |
| An agent still uses the old mode's server | Agents read config at startup: restart the agent. |
| Docker mode: the viewer doesn't start | `docker compose logs web` |
| Claude Code doesn't list a skill, or shows an old description | Re-run setup (new skills and frontmatter changes need it), then restart Claude Code. |
| Setup says "Claude Code not found" but you use it | Run `claude` once so `~/.claude` exists, or put its folder (e.g. `~/.local/bin`) on PATH, then re-run setup. |
| `docker compose down`: "network ... Resource is still in use" | An agent's MCP server container is still running. Use [teardown](getting-started.md#stopping) instead. |
| "`.claude/skills/<name>` wasn't written by setup" | A skill was created in `.claude/skills/` directly. Move it to `.agents/skills/` and re-run setup. |
