# 0005. Platforms are packs, and there is no list of allowed sources

Status: accepted
Date: 2026-11-21

## Context

The first version had Clay and LinkedIn written straight into the domain, the use cases, the MCP tools and the
`scout` skill. Adding a second place to search would have meant editing all four.

## Decision

A platform is just a short name (`clay`, `linkedin`) that arrives as data. Everything specific to one platform lives
in its pack: a skill, a setup entry, and, only if its profile URLs identify people, one small class. What's in a pack
and how to add one is in [Platforms](../guide/developing/platforms.md).

The server keeps no list of known sources. Any valid name starts a search.

## Why

- A new source needs no server code at all. That was the goal: adding a place to search should be adding files, not
  editing the core.
- It follows from [0004](0004-mcp-server-only-stores.md). The server never calls a platform, so it has no reason to
  know which ones exist.
- A whitelist would bring back the edit-per-platform problem, just in a smaller file.
- Jobs and companies come next and will use the same names, so the idea had to live outside "people".

## What I turned down

- **An enum or registry of sources.** It catches typos, but every new platform needs a code change and a rebuild.
- **A plugin interface per platform in the server.** Ruled out by 0004.

## What it costs

- A typo in a source name quietly starts a brand new search instead of failing. The only guard is that each pack's
  skill states its name exactly once and agents copy it from there.
- `scout` finds parts of a pack skill by heading name. That's a contract that lives in markdown, so nothing breaks
  loudly when somebody renames a heading.
