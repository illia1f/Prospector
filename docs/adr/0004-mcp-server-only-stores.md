# 0004. The Prospector MCP server only stores, it never calls a platform

Status: accepted
Date: 2026-11-21

## Context

People get found on outside platforms (Clay today, more later). Somebody has to call those platforms. It can be the
Prospector server, or it can be the agent.

## Decision

The agent does it. An agent searches a platform through that platform's own MCP server, then saves what it found
through the `prospector` tools. The `prospector` process only reads and writes the local database. It has no HTTP
clients, no API keys and no connectors.

The Codex Clay bridge is an explicit exception to the executable boundary. The `clay` entry launches the same
published binary with `--clay-bridge` in a separate process. That invocation forwards requests to Clay's hosted
MCP server and owns the OAuth flow and credential cache. Codex applies the `clay` tool approvals before calling
the bridge. The local database belongs to the `prospector` invocation.

## Why

- The platforms already ship MCP servers. Writing my own connector would mean redoing their auth, paging and rate
  limits, and then keeping up every time they change something.
- Spending stays visible. Clay calls cost credits. When the agent makes the call, the permission prompt is right
  there in front of me. A server-side connector would spend quietly in the background.
- No secrets in this repository or in the database. Logins live with the agent.
- The server stays small and easy to test: database in, database out.

## What I turned down

- **Connectors inside the server**, one per platform. That's a code change and a release for every new platform.
- **Plugins loaded at runtime from separate assemblies.** Same idea with more machinery. Way too much for one user.
- **Background fetchers and sync jobs in the server.** If I want sync later, it will be a skill an agent runs, not a
  service.

## What it costs

- Nothing happens unless an agent session is running. There are no scheduled refreshes.
- How good a search is depends on the skill text and on the agent following it. A connector would be boring and
  predictable, and that has some value.
- Each platform needs a well written skill. See [0005](0005-platforms-are-packs.md).
