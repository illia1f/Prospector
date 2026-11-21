# Prospector

A personal job-search system: a SQLite database of people, prospects, jobs and applications, an MCP server that lets
agents (Claude Code or Codex) search and record people, and a Blazor app where I review what the agents found.

## How it fits together

```
Claude Code / Codex ──/scout──▶ Clay MCP (find people)
     │
     └──────────────────────────▶ Prospector MCP ──▶ data/prospector.db ◀── Web viewer (me: accept / reject)
                                  (src/Prospector.Mcp)                     (src/Prospector.Web)
```

1. An agent runs `/scout`, searches a platform (Clay today), and saves every page through the Prospector MCP server.
   New people become **prospects**; people already known are skipped.
2. The agent scores prospects against a rubric.
3. I open the web viewer, review the triage queue and accept, reject or snooze each prospect.
   Accepted prospects become **people** in my network. Agents can't make that decision.

## Quick start

One command, in Docker or on the .NET SDK, builds everything, connects Claude Code and Codex and opens the viewer:
see [Setup](docs/guide/setup.md#quick-start).

## Developing

Requires the .NET SDK in `global.json`. Run from the repository root.

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test | `dotnet test` |
| Run the web viewer | `dotnet run --project src/Prospector.Web`, then open the URL it prints |
| Update the agents' MCP server after a code change | Run setup again ([Setup](docs/guide/setup.md)) |

The database is created and migrated automatically the first time either app starts.

## More

- [Setup](docs/guide/setup.md): Docker or local, agent configs, troubleshooting
- [Architecture](docs/guide/architecture.md): projects, layers, where code goes
- [Database](docs/guide/database.md): where the data lives, changing the schema, backups
- [MCP server](docs/guide/mcp-server.md): tools for agents, connecting Claude Code
- [Platforms](docs/guide/platforms.md): how people are identified, and how to add a place to search
- [Web viewer UI](docs/guide/ui.md): the theme and the rules every page follows
- [Roadmap](docs/guide/roadmap.md): features planned next, and what is not planned
- [Decisions](docs/adr/README.md): why things are built the way they are
