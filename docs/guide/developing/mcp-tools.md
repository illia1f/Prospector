# MCP tools

The MCP server in `src/Prospector.Mcp` gives agents (Claude Code, Codex) access to the database over stdio. Each tool's full description, the text
agents read, is in its `[Description]` attribute in `src/Prospector.Mcp/Tools/`.

## Tools

| Tool | What it does | Changes data |
|---|---|---|
| `get_search_state` | Where a search slice stopped: next page, cursor, whether it is exhausted | no |
| `commit_search_page` | Saves one page from a source: cursor, returned profiles, new prospects, all at once | yes |
| `list_prospects` | Prospects by status, best score first | no |
| `evaluate_prospect` | Stores a rubric score and reasons | yes |
| `find_people` | People already in my network, by name or company | no |

Both search tools take a `source`: the name of the platform the search ran on ([Platforms](platforms.md)).

Accepting, rejecting and snoozing prospects is deliberately missing: those decisions happen in the web viewer.

## Connecting agents

Setup registers the server as `prospector` for Claude Code (`.mcp.json`) and Codex (`.codex/config.toml`), started from
`publish/mcp/` in local mode or as a container in Docker mode: see [Agent config](agent-config.md). After changing server code, run
setup again ([Getting started](../using/getting-started.md)).

## Errors agents see

Expected failures come back as readable tool errors, for example
"Expected page 2 of search 9e6ff40a3d3da2ee, got 1 … reload the search state."
Anything unexpected returns a generic error; the details go to the server log (stderr).
